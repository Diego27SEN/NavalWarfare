# Bitácora del juego — NavalWarfare

Resumen general del proyecto (estado actual del repositorio al 14/12/2026).

---

## 1. Descripción general

- **Tipo de juego:** juego táctico naval por turnos en 3D.
- **Motor:** Unity **6000.3.23f1** (Unity 6.3), pipeline **URP 17.3.0** (configs PC y Mobile en `Assets/Settings`).
- **Nombre del repositorio:** `NavalWarfare-PFINAL3CICLO-JDF` (proyecto final del tercer ciclo, iniciales JDF).
- **Ruta de scripts propios:** `Assets/Tactical Naval Warfare/Scripts` (namespace global `Assembly-CSharp`).
- **Idioma de la interfaz:** Unity Localization con locales **English, Spanish y French** (`Assets/ThirdParty/Localization`).

### Flujo de escenas (según `EditorBuildSettings.asset`)

| # | Escena | Rol |
|---|--------|-----|
| 0 | `Assets/Scenes/UI/OpeningMainScene.unity` | Menú de apertura / inicio |
| 1 | `Assets/Scenes/UI/SelectorScene.unity` | Selección de nombres de barcos y jugadores |
| 2 | `Assets/Scenes/Tests/TestCinematic.unity` | **Escena principal de gameplay (mapa 1)** |
| 3 | `Assets/Scenes/UI/CreditsScene.unity` | Créditos |

Escenas adicionales no incluidas en build pero referenciadas por código: `ModeSelector`, `WinnerScene`, `SelectScene`, `MAINPAGE`, `Title Base`, `BetaGameUI` y escenas de prueba (`Prototipo`, `Rename`, `Grafo`, `Cards`, `FeelCardsUI`).

---

## 2. Bucle de juego

1. **Menú de apertura** (`OpeningMainScene`): música (`TitleSounds` + `SoundManager`), selector de idioma (`LocalizeGame`) y botones (`ScenesController`).
2. **Selección de nombres** (`SelectorScene`): `PlayerNamesUI` guarda los nombres (A–D) en el ScriptableObject `PlayerNames`.
3. **Partida** (`TestCinematic`):
   - Cinemática de introducción (`CinematicController`): oculta la UI, recorre 5 cámaras Cinemachine durante 5 s cada una, activa la cámara de gameplay e inicia el turno.
   - Cada turno: el jugador puede **moverse** (input relativo a la cámara) y **apuntar** el cañón (manteniendo pulsado `Player.ToggleMouse`).
   - **Tirar dado** (`DiceTurnController`): dado de 6 caras → 1–3 = 1 disparo, 4–5 = 2 disparos, 6 = 3 disparos.
   - **Disparar** (`ShootController`): solicita una bala al pool, aplica impulso en el punto de disparo, la cámara sigue la bala (`BulletCameraController`) y al impactar se devuelve al pool.
   - **Finalizar turno** manual (`Player.Next`) o por tiempo agotado (**20 s**, pausable durante el vuelo de la bala).
   - Al quedar un solo barco vivo se guarda el ganador en `PlayerNames` y se carga `WinnerScene`.

### Componentes del bucle

| Sistema | Script(s) | Responsabilidad |
|---------|-----------|-----------------|
| Datos de partida | `GameManager` | Registra jugadores, barcos y turnos; expone `RollDice`, `EndTurn`, `ForceEndTurn`, `CanExecuteShot`; crea `DiceTurnController` y `MatchAnalyzer`. |
| Turnos (barcos) | `TurnManager`, `TurnNode` | Lista circular doblemente enlazada de `ShipController`; timer de 20 s; `StartTurn`/`EndTurn`/`NextTurn`; `RemoveShipFromTurnOrder`; `CheckWinner`. |
| Turnos (jugadores) | `DiceTurnController`, `QueueTurn`, `TurnSystemData` | Cola `LinkedList<PlayerGameDatabase>`; dado, disparos restantes y avance de jugador. |
| Barcos | `ShipController` | Movimiento con `Rigidbody` (cinemático fuera de turno, dinámico en turno), rotación suave, activa/desactiva input y cañón por turno. |
| Vida | `ShipHealth` | Implementa `IDamageable`; al llegar a 0 saca el barco del orden de turno y lo desactiva. |
| Estadísticas (sin uso) | `ShipStats` | Salud/escudo/soldados con `ApplyStatBuff(CardsDatabase)` (código aislado). |
| Cañón | `CannonController`, `CannonInputs` | Giro yaw/pitch con límites verticales (-60°..20°), bloqueo de cursor al apuntar. |
| Disparo | `ShootController`, `CannonBall`, `BaseProjectile`, `TrajectoryPredictor`, `BulletCameraController` | Pool de balas (`poolId = "CannonBall"`), retroceso con DOTween, parallax/cámara de bala, predicción de trayectoria con `LineRenderer` y marcador. |
| Pool | `PoolManager`, `PoolConfigDatabase`, `PoolConfigCollectionData` | Singleton con `Queue<GameObject>` por `poolID`; tamaño inicial 1 para `CannonBall`; expansión dinámica. |
| Input | `PlayerInputSystem`, `InputSystem_Actions.inputactions` | Mapa `Player`: Move, Look, ToggleMouse, PauseGame, Next. |
| Análisis | `MatchAnalyzer` | Consultas LINQ (jugador en peligro, barcos con daño > 30, ranking por puntuación, biomas con "Kraken"). |
| Audio | `AudioManager` (vacío), `SoundManager`, `TitleSounds` | AudioMixer con sliders de música/SFX/extras y listas de clips. |
| Progreso | `SceneLoadManager`, `PauseManager` | Panel de carga (progreso simulado) y pausa con `Time.timeScale`. |

---

## 3. Habilidades, power-ups y cartas

### Armas temporales (`ITemporaryWeapon` / `BaseSkill`)

- **`GatlingGunSkill`**: ráfaga de 4 balas, cadencia 0.2 s, daño 2 por bala, dispersión aleatoria, impulso 150. Consume munición por ráfaga.
- **`MortarSkill`**: 1 bala por disparo vía pool, daño 60, fuerza hacia arriba 200 + adelante 150.
- **`AquaticAgilitySkil`**: +20 de `moveSpeed` durante 120 s (no hereda de `BaseSkill`).
- **`MaritimeBlockadeSkill`**: instancia 3 minas (`Resources/MinaMarina`) alrededor de objetos con tag `Ship`.
- **`SkillManager.EquiparHabilidadAlBarcoActivo(tipo)`**: añade `"Gatling"` o `"Mortar"` al barco activo (reemplazando la anterior).
- **`SkillFactory`**: aplica habilidades por `abilityID` (`"AgilidadAcuatica"`, `"BloqueoMaritimo"`, `"GatlingGun"`, `"Mortero"`). No está conectado a ningún flujo.

### Power-ups

- **`BasePowerUp`**: `OnTriggerEnter` con tag `"Ship"` → `ApplyEffect` y se destruye.
- **`MysteryCratePowerUp`**: 50 % de probabilidad de curar 50 de vida (máximo 400) o de hacer 50 de daño.

### Cartas (datos, sin flujo de juego conectado)

- `CardsDatabase` (SO): `NameCart`, `Description`, `CardType` (Common/Rare/Epic/Legendary), `cardIcon`, `Category` (StatBuff/ComplexHability), `statToBuff` (Salud/Escudo/Soldados), `buffAmount`, `abilityID` (string).
- `CardDeckData`: diccionario de cartas disponibles.
- Contenido `Database`: **12 cartas** — 3 comunes (Refuerzos, Recuperación, Blindaje), 3 raras, 4 épicas (incluye Agilidad Acuática y Bloqueo Marítimo) y 2 legendarias (Gatling Gun y Mortero).

---

## 4. Animales, hazards y máquina de estados

- **Patrón estado**: `StateMachine` + `IState` (`Enter`/`Update`/`Exit`).
- **`SubmarineBombState`** (mina marina): estados `DriftState` (patrulla con `NavMeshAgent`), `ExplodeState` (VFX + espera 0.8 s) y `DeadState` (destrucción). Al chocar con un barco hace 60 de daño. Tiene 50 de vida propia.
- **`SharkController`**: patrulla en órbita (`centerPoint`, velocidad angular 4°/s, radio 500) con `NavMeshAgent`; hace 15 de daño al tocar un `ShipHealth`.
- **`BirdController`**: deambulación aleatoria (`roamRadius = 300`, velocidad 10–20). Decorativo.
- **`animalsController`**: deambulación aleatoria (`roamRadius = 30`, velocidad 2–4). Decorativo.
- Los NavMeshes están en `Assets/Scenes/Tests/TestCinematic/` (tiburón, mina, gaviota, isla 3).

---

## 5. Datos y ScriptableObjects

Los datos viven en `Assets/Tactical Naval Warfare/ScriptableObjects`:

- **`Database/`** — definiciones (`BiomeDatabase`, `CannonDatabase`, `CardsDatabase`, `CrewmanDatabase`, `PlayerGameDatabase`, `PoolConfigDatabase`, `ShipDatabase`):
  - **4 biomas**: Antártida, Triángulo de las Bermudas, Ruinas Marítimas, Tropical (`WindMaximum = 10`).
  - **4 cañones**: Blue, Green, Red, Yellow (daño 30, rango 180).
  - **4 barcos**: Blue "El Huascar", Green "La Piinta", Red "La Esmeralda", Yellow "Colonizador" (400 de vida).
  - **4 jugadores** (Yellow=1, Blue=2, Red=3, Green=4), cada uno con barco y tripulante; `npcsLive = 8`.
  - **4 tripulantes**: Esteban, Pepito, Pancho, Gus (`ImpactResistance = 10.5`).
  - **1 config de pool**: `CannonBall` (initialSize 1).
- **`SO/`** — instancias runtime (`BiomeCollectionSO`, `CardDeckSO`, `CrewmanCollectionSO`, `PlayerRuntimeSetSO`, `PoolConfigCollectionSO`, `ShipCatalogSO`, `TurnSystemSO`, `PlayerNames`). Varias usan `SerializedScriptableObject` de Odin.
- **Enums**: `ShipType` (`ShipRed`, `ShipYellow`, `ShipGreen`, `ShipBlue`), `CardType`, `SkillCategory`, `StatType`.
- **Interfaces**: `IDamageable`, `IPoolable`, `IState`, `ITemporaryWeapon`.

### Sistema de grafo / árbol de habilidades (prototipo)

- `Node<T>`, `NonOrientedGraph<T>` (lista de adyacencia y matriz, solo logs), `GraphManager` (demo A–D), `SkillNode<T>` y `SkillTree` (raíz + hijo con `CardsDatabase`). No está conectado al gameplay.

---

## 6. UI y menús

| Script | Función |
|--------|---------|
| `ScenesController` | Navegación con fade entre escenas (`MainPage`, `SelectorScene`, `Map1`, `ModeScene`, `CreditsScene`, `Winning`) y salida del juego. |
| `SoundManager` | AudioMixer con sliders de música, SFX y extras; `PlayMusicTrack`, `PlaySFX`, `PlayExtra`. |
| `TitleSounds` | Reproduce la música de título al iniciar la escena. |
| `PlayerNamesUI` | Guarda los nombres A–D en `PlayerNames`. |
| `WinnerUI` | Muestra el nombre del ganador en `WinnerScene`. |
| `LocalizeGame` | Cambia el locale seleccionado (es/en/fr). |
| `GameplayUI` | Botones de dado, finalizar turno y disparo. |
| `TurnMeshUI` (`TextMeshUI.cs`) | Mensajes de estado ("¡Tira el dado…!", "¡Sin disparos!", "Disparos: N"). |
| `TimerUI` | Muestra el tiempo restante del turno. |
| `PauseManager` | Pausa con `Player.PauseGame` y recarga de escena. |
| `SceneLoadManager` | Panel de carga con barra (progreso simulado). |
| `FadeOutText` | Desvanece textos y desactiva el objeto. |
| `UIManager` | Stub vacío. |

---

## 7. Arte, audio y contenido propio

- **`Assets/Prefabs/`**: 4 islas (bermuda, glaciar, oscura, tropical), `Animals`, `Bomb`, `CannonBase` (por color), `Crews`, `GatlingGun`, `ImpactMarker`, `Mortar`, `Ships` (con `Velas`).
- **`Assets/Audio/`**: `Extras` (10 mp3 UI), `Music` (10 mp3: Title, Main, Map 1, Selection, Selector, Credits, Winning, Sea Ambient…), `SFX` (10 mp3: Cannon, Hits, Minigun, Mortar, Seagull, Bell, Ship break, Splash…), `Voiceovers` (vacía).
- **`Assets/Sprites/`**: 33 imágenes (iconos de UI, banderas, fondos, logo de victoria…).
- **`Assets/Tactical Naval Warfare/Models/`**: modelos 3D del juego.
- **`Assets/Animations/`**: vacía.

---

## 8. Paquetes y terceros

**Paquetes (`Packages/manifest.json`)**: URP 17.3.0, Cinemachine 3.1.6, Input System 1.20.0, Localization 1.5.11, AI Navigation 2.0.14, Timeline 1.8.13, ProBuilder 6.1.2, uGUI 2.0.0, Visual Scripting 1.9.12, Test Framework 1.6.0, Post Processing 3.5.4, Addressables (por configuración), `com.coplaydev.unity-mcp` (MCP para editar Unity desde IA), `com.febucci.custom-hierarchy`.

**Assets de terceros**:
- **Feel v5.9.1 (MoreMountains)** + **Nice Vibrations 4.1.2 (Lofelt)** — feedbacks de juego (impactos de barco, agua, tripulación) y vibración.
- **Cartoon FX Remaster FREE (JMO Assets)** — VFX de explosiones, impactos, agua, etc.
- **DOTween (Demigiant)** — animaciones (retroceso del cañón, fades).
- **Odin Inspector (Sirenix)** — inspector avanzado, `SerializedScriptableObject`.
- **Fantasy Skybox FREE** — skyboxes.
- **TextMesh Pro**, **Addressables** y **Localization** (integradas).

---

## 9. Observaciones y deuda técnica detectada

- **Doble sistema de turnos**: `TurnManager` itera `ShipController[]` y `DiceTurnController` itera la cola de `PlayerGameDatabase`; su alineación depende de la configuración de la escena.
- **Doble `StartGame()`**: se llama en `TurnManager.Start()` y al final de la cinemática (`CinematicController`); puede reiniciar el timer del primer turno.
- **Habilidades**: `ShootController.FireCannon()` delega en `ITemporaryWeapon` sin validar el dado ni descontar disparos; `SkillManager` añade las skills al root del barco pero estas buscan `ShootController` (que está en un hijo); `ResetWeapon()` nunca se llama, por lo que `currentBullets` puede quedar a 0. `SkillFactory` no se usa.
- **`CannonController.activeWeapon`** nunca se asigna desde código; `ShipController.AttemptAttack()` es código huérfano.
- **`MysteryCratePowerUp`** busca `ShipHealth` en el collider que choca; si `ShipHealth` está en un hijo, no aplica el efecto.
- **`ShipHealth.TakeDamage`** desactiva solo su propio GameObject; si está en un hijo, el barco raíz sigue activo.
- **`MaritimeBlockadeSkill`** incluye al propio barco como objetivo; `SubmarineBombState` tiene el daño en área comentado.
- **Datos de cartas desincronizados**: los `.asset` usan campos antiguos (`healthBonus`, `shieldBonus`, `soldierBonus`, `abilityID` numérico) mientras el script espera `statToBuff`, `buffAmount`, `abilityID` string.
- **Código/no usado**: `UIManager`, `AudioManager`, `ShipStats`, `GraphManager`, `SkillTree`, `SkillNode`, `TargetShips`, `AttemptAttack`, `ImpactFeedBackManager`.
- **Navegación**: `ScenesController` carga escenas (`ModeSelector`, `WinnerScene`, `SelectScene`) que no están en build settings; habría que añadirlas o ajustar las rutas.
- **`SceneLoadManager`** simula la barra de carga sin carga asíncrona real.
- **`SelectScene` / `Title Base`** referencian scripts no encontrados (`MapManager`, `PassSelectMode`).
- **`TestMenuItem`** (editor): menú `Tools/Doom/Saludar` para teletransportar/simular caída (herramienta de pruebas).

---

## 10. Estructura de carpetas

```
Assets/
├─ Tactical Naval Warfare/         ← proyecto propio
│  ├─ Scripts/
│  │  ├─ Core/
│  │  │  ├─ Manager/     (GameManager, TurnManager, PoolManager, SkillManager, GraphManager, AudioManager)
│  │  │  ├─ Skills/      (GatlingGun, Mortar, AquaticAgility, MaritimeBlockade)
│  │  │  ├─ ScriptsPadre/ (BaseSkill, BaseProjectile, BasePowerUp)
│  │  │  ├─ StatePattern/ (StateMachine, SubmarineBombState, Drift/Explode/Dead, Shark, Bird, animals)
│  │  │  ├─ Nodes/       (Node, NonOrientedGraph, SkillNode, SkillTree, TurnNode)
│  │  │  ├─ Queue/       (QueueTurn)
│  │  │  ├─ UI/          (ScenesController, SoundManager, PauseManager, PlayerNamesUI, WinnerUI…)
│  │  │  ├─ Cinematics/  (CamaraControlller, TargetShips)
│  │  │  ├─ Factory/     (SkillFactory)
│  │  │  ├─ LINQ/        (MatchAnalyzer)
│  │  │  └─ Editor/      (TestMenuItem)
│  │  ├─ Dictionarys_Data/ (Data_Base + Dictionary_Data)
│  │  ├─ Enums/          (ShipType, CardsEnums)
│  │  └─ Interfaces/     (IDamageable, IPoolable, IState, ITemporaryWeapon)
│  ├─ ScriptableObjects/ (Database/ + SO/)
│  └─ Models/
├─ Scenes/
│  ├─ UI/                (menús y pantallas)
│  └─ Tests/             (TestCinematic = gameplay, prototipos)
├─ Prefabs/  Audio/  Sprites/  Animations/  Resources/  Settings/
├─ ThirdParty/           (Feel, Odin, Addressables, Localization, TMP)
├─ Feel/  JMO Assets/  Fantasy Skybox FREE/  Plugins/
├─ InputSystem_Actions.inputactions
└─ AddressableAssetsData/
```

---

## 11. Cómo probar el proyecto

1. Abrir `NavalWarfare` con Unity **6000.3.23f1**.
2. Escena principal de gameplay: `Assets/Scenes/Tests/TestCinematic.unity`.
3. Para el flujo completo desde menú: reproducir `OpeningMainScene` (build index 0) o lanzar build; el orden es `OpeningMainScene → SelectorScene → TestCinematic → … → WinnerScene`.
4. Controles: mover (input `Player.Move`), mantener `Player.ToggleMouse` para apuntar, botón de dado, botón de disparo y botón de finalizar turno (o tecla `Player.Next`).
