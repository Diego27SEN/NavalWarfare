using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class MenuBattleController : MonoBehaviour
{
    private class MenuShipRuntime
    {
        public Transform root;
        public float orbitRadius;
        public float angularSpeed;
        public float phaseOffset;
        public float bobAmplitude;
        public float bobSpeed;
        public float rollAmplitude;
        public float pitchAmplitude;
        public Transform cannon;
        public Vector3 cannonLocalPos;
        public float recoilTimer;
        public Vector3 recoilOffset;
    }

    private class PooledShot
    {
        public Transform tr;
        public Vector3 start;
        public Vector3 end;
        public float duration;
        public float elapsed;
        public float arcHeight;
        public bool active;
    }

    [Header("Referencias")]
    [SerializeField] private SoundManager soundManager;
    [SerializeField] private int cannonSfxIndex = 0;

    [Header("Barcos")]
    [SerializeField] private GameObject[] shipPrefabs;
    [SerializeField] private Vector3 battleCenter = new Vector3(560f, 0f, -200f);
    [SerializeField] private float[] orbitRadii = { 72f, 116f, 160f, 204f };
    [SerializeField] private float angularSpeed = 5f;
    [SerializeField] private float[] phaseOffsets = { 20f, 110f, 200f, 290f };
    [SerializeField] private float orbitZScale = 0.85f;
    [SerializeField] private float shipFloatHeight = 0.8f;

    [Header("Disparo")]
    [SerializeField] private float minInterval = 2f;
    [SerializeField] private float maxInterval = 4f;
    [SerializeField] private int bulletPoolSize = 16;

    [Header("VFX")]
    [SerializeField] private GameObject muzzleFlashPrefab;
    [SerializeField] private GameObject smokePrefab;
    [SerializeField] private GameObject explosionPrefab;
    [SerializeField] private GameObject splashPrefab;
    [SerializeField] private int vfxPoolPerType = 6;

    [Header("UI")]
    [SerializeField] private CanvasGroup sidePanelGroup;
    [SerializeField] private RectTransform sidePanelRect;
    [SerializeField] private RectTransform titleRect;
    [SerializeField] private Button[] animatedButtons;

    private readonly List<MenuShipRuntime> ships = new List<MenuShipRuntime>();
    private readonly List<PooledShot> shots = new List<PooledShot>();
    private readonly List<GameObject> flashPool = new List<GameObject>();
    private readonly List<GameObject> smokePool = new List<GameObject>();
    private readonly List<GameObject> explosionPool = new List<GameObject>();
    private readonly List<GameObject> splashPool = new List<GameObject>();
    private float shotTimer;

    private static readonly Vector3 PanelHiddenOffset = new Vector3(-300f, 0f, 0f);

    private void Awake()
    {
        SetupShips();
        ResolveBattleCenter();
        SetupBulletPool();
        BuildVfxPool(flashPool, muzzleFlashPrefab);
        BuildVfxPool(smokePool, smokePrefab);
        BuildVfxPool(explosionPool, explosionPrefab);
        BuildVfxPool(splashPool, splashPrefab);
    }

    private void Start()
    {
        shotTimer = Random.Range(minInterval, maxInterval);
        PlayIntro();
        SetupButtonHover();
    }

    private void SetupShips()
    {
        if (shipPrefabs == null) return;

        for (int i = 0; i < shipPrefabs.Length; i++)
        {
            if (shipPrefabs[i] == null) continue;

            GameObject go = Instantiate(shipPrefabs[i], transform);
            go.name = "MenuShip_" + shipPrefabs[i].name;
            RemoveRuntimeComponents(go);

            var runtime = new MenuShipRuntime
            {
                root = go.transform,
                orbitRadius = orbitRadii[Mathf.Min(i, orbitRadii.Length - 1)],
                angularSpeed = angularSpeed,
                phaseOffset = phaseOffsets[Mathf.Min(i, phaseOffsets.Length - 1)] * Mathf.Deg2Rad,
                bobAmplitude = 1.2f,
                bobSpeed = 0.55f + i * 0.11f,
                rollAmplitude = 3f,
                pitchAmplitude = 1.2f
            };

            runtime.cannon = FindCannon(go.transform);
            runtime.cannonLocalPos = runtime.cannon != null ? runtime.cannon.localPosition : new Vector3(0f, 8f, 24f);
            ships.Add(runtime);
        }
    }

    private static bool IsWaterAt(Vector3 worldPos, float radius)
    {
        Vector3 origin = new Vector3(worldPos.x, 400f, worldPos.z);
        if (Physics.Raycast(origin, Vector3.down, 900f, ~0, QueryTriggerInteraction.Ignore)) return false;
        if (Physics.SphereCast(origin, radius, Vector3.down, out _, 900f, ~0, QueryTriggerInteraction.Ignore)) return false;
        return true;
    }

    private bool FormationClear(Vector3 center, float clearance)
    {
        float zScale = Mathf.Max(0.1f, orbitZScale);
        foreach (var ship in ships)
        {
            for (int k = 0; k < 24; k++)
            {
                float a = k * Mathf.PI * 2f / 24f;
                var p = new Vector3(center.x + Mathf.Cos(a) * (ship.orbitRadius + clearance), 0f, center.z + Mathf.Sin(a) * (ship.orbitRadius + clearance) * zScale);
                if (!IsWaterAt(p, clearance * 0.5f)) return false;
            }
        }
        return true;
    }

    private void ResolveBattleCenter()
    {
        if (FormationClear(battleCenter, 8f)) return;

        for (int ring = 1; ring <= 120; ring++)
        {
            float r = ring * 6f;
            int samples = Mathf.Max(8, Mathf.CeilToInt(2f * Mathf.PI * r / 6f));
            for (int s = 0; s < samples; s++)
            {
                float a = s * Mathf.PI * 2f / samples;
                var test = new Vector3(battleCenter.x + Mathf.Cos(a) * r, battleCenter.y, battleCenter.z + Mathf.Sin(a) * r);
                if (FormationClear(test, 8f)) { battleCenter = test; return; }
            }
        }
    }

    private static void RemoveRuntimeComponents(GameObject go)
    {
        foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null) continue;
            Destroy(mb);
        }
        foreach (var lr in go.GetComponentsInChildren<LineRenderer>(true)) Destroy(lr);
        foreach (var rb in go.GetComponentsInChildren<Rigidbody>(true)) Destroy(rb);
        foreach (var col in go.GetComponentsInChildren<Collider>(true)) Destroy(col);
    }

    private static Transform FindCannon(Transform root)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.ToLowerInvariant().Contains("base_cannon")) return t;
        }
        return null;
    }

    private void SetupBulletPool()
    {
        GameObject templateGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        templateGo.name = "MenuBulletTemplate";
        templateGo.SetActive(false);
        templateGo.transform.SetParent(transform, false);
        templateGo.transform.localScale = Vector3.one * 1.25f;
        var renderer = templateGo.GetComponent<Renderer>();
        renderer.sharedMaterial.color = new Color(0.1f, 0.1f, 0.12f, 1f);
        Destroy(templateGo.GetComponent<Collider>());

        for (int i = 0; i < bulletPoolSize; i++)
        {
            var shot = new PooledShot
            {
                tr = Instantiate(templateGo, transform).transform,
                active = false
            };
            shot.tr.name = "MenuBullet_" + i;
            shot.tr.gameObject.SetActive(false);
            shots.Add(shot);
        }
        Destroy(templateGo);
    }

    private void BuildVfxPool(List<GameObject> pool, GameObject prefab)
    {
        pool.Clear();
        if (prefab == null) return;
        for (int i = 0; i < vfxPoolPerType; i++)
        {
            GameObject go = Instantiate(prefab, transform);
            go.name = prefab.name + "_Pooled_" + i;
            go.SetActive(false);
            pool.Add(go);
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        UpdateShips(dt);
        UpdateShots(dt);

        if (ships.Count >= 2)
        {
            shotTimer -= dt;
            if (shotTimer <= 0f)
            {
                shotTimer = Random.Range(minInterval, maxInterval);
                FireRandomShot();
            }
        }
    }

    private void UpdateShips(float dt)
    {
        float time = Time.time;
        float zScale = Mathf.Max(0.1f, orbitZScale);
        foreach (var ship in ships)
        {
            float phase = ship.phaseOffset + time * ship.angularSpeed * Mathf.Deg2Rad;
            float x = battleCenter.x + Mathf.Cos(phase) * ship.orbitRadius;
            float z = battleCenter.z + Mathf.Sin(phase) * ship.orbitRadius * zScale;
            float y = battleCenter.y + shipFloatHeight + Mathf.Sin(time * ship.bobSpeed + ship.phaseOffset) * ship.bobAmplitude;
            ship.root.position = new Vector3(x, y, z);

            float dir = Mathf.Sign(ship.angularSpeed);
            Vector3 tangent = new Vector3(-Mathf.Sin(phase), 0f, Mathf.Cos(phase) * zScale) * dir;
            float yaw = Mathf.Atan2(tangent.x, tangent.z) * Mathf.Rad2Deg;
            float roll = ship.rollAmplitude * Mathf.Sin(time * 0.45f * ship.bobSpeed + ship.phaseOffset * 1.7f);
            float pitch = ship.pitchAmplitude * Mathf.Sin(time * 0.6f + ship.phaseOffset * 0.8f);
            ship.root.rotation = Quaternion.Euler(pitch, yaw, roll);

            if (ship.cannon != null)
            {
                if (ship.recoilTimer > 0f)
                {
                    ship.recoilTimer -= dt;
                    float k = Mathf.Clamp01(ship.recoilTimer / 0.35f);
                    ship.cannon.localPosition = ship.cannonLocalPos + ship.recoilOffset * k;
                }
                else
                {
                    ship.cannon.localPosition = ship.cannonLocalPos;
                }
            }
        }
    }

    private void UpdateShots(float dt)
    {
        for (int i = 0; i < shots.Count; i++)
        {
            var shot = shots[i];
            if (!shot.active) continue;

            shot.elapsed += dt;
            float t = Mathf.Clamp01(shot.elapsed / shot.duration);
            Vector3 pos = Vector3.Lerp(shot.start, shot.end, t);
            pos.y += Mathf.Sin(t * Mathf.PI) * shot.arcHeight;
            shot.tr.position = pos;

            if (t >= 1f)
            {
                shot.active = false;
                shot.tr.gameObject.SetActive(false);
                SpawnImpact(shot.end);
            }
        }
    }

    private void FireRandomShot()
    {
        if (ships.Count < 2) return;

        int shooterIndex = Random.Range(0, ships.Count - 1);
        int targetIndex = shooterIndex + 1;

        var shooter = ships[shooterIndex];
        var target = ships[targetIndex];

        Vector3 toTarget = target.root.position - shooter.root.position;
        toTarget.y = 0f;
        Vector3 dir = toTarget.sqrMagnitude > 0.01f ? toTarget.normalized : shooter.root.forward;

        Vector3 muzzle = shooter.cannon != null
            ? shooter.cannon.position + dir * 3f + Vector3.up * 1.5f
            : shooter.root.position + dir * 34f + Vector3.up * 8f;
        Vector3 impact = target.root.position + target.root.forward * Random.Range(-12f, 12f) + target.root.right * Random.Range(-5f, 5f);
        impact.y = battleCenter.y + 4f;

        float distance = Vector3.Distance(muzzle, impact);
        float duration = Mathf.Clamp(distance / 60f, 0.9f, 2.4f);
        float arc = Mathf.Clamp(distance * 0.24f, 16f, 46f);

        PooledShot shot = GetFreeShot();
        if (shot == null) return;

        shot.start = muzzle;
        shot.end = impact;
        shot.duration = duration;
        shot.elapsed = 0f;
        shot.arcHeight = arc;
        shot.active = true;
        shot.tr.position = muzzle;
        shot.tr.gameObject.SetActive(true);

        PlayVfx(muzzle, flashPool, 0.8f);
        PlayVfx(muzzle, smokePool, 1f);

        if (shooter.cannon != null)
        {
            shooter.recoilOffset = new Vector3(0f, 0f, -0.5f);
            shooter.recoilTimer = 0.35f;
        }

        if (soundManager != null) soundManager.PlaySFX(cannonSfxIndex);
    }

    private PooledShot GetFreeShot()
    {
        foreach (var shot in shots)
            if (!shot.active) return shot;
        return null;
    }

    private void SpawnImpact(Vector3 pos)
    {
        bool hitShip = false;
        foreach (var ship in ships)
        {
            if (Vector3.Distance(ship.root.position, pos) < 20f) { hitShip = true; break; }
        }

        if (hitShip)
        {
            PlayVfx(pos + Vector3.up * 6f, explosionPool, 1.2f);
        }
        else
        {
            pos.y = battleCenter.y + 1f;
            PlayVfx(pos, splashPool, 1.6f);
        }
    }

    private void PlayVfx(Vector3 position, List<GameObject> pool, float scale)
    {
        if (pool == null || pool.Count == 0) return;

        GameObject go = null;
        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i] != null && !pool[i].activeSelf) { go = pool[i]; break; }
        }
        if (go == null) go = pool[0];
        if (go == null) return;

        go.transform.position = position;
        go.transform.localScale = Vector3.one * scale;
        go.SetActive(true);

        float life = 0f;
        foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
        {
            ps.Clear(true);
            ps.Play(true);
            var main = ps.main;
            life = Mathf.Max(life, main.duration + main.startLifetime.constantMax);
        }
        if (life <= 0.05f) life = 2f;
        StartCoroutine(DeactivateAfter(go, life));
    }

    private IEnumerator DeactivateAfter(GameObject go, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (go != null) go.SetActive(false);
    }

    private void PlayIntro()
    {
        if (sidePanelGroup != null)
        {
            sidePanelGroup.alpha = 0f;
            sidePanelGroup.DOFade(1f, 0.8f).SetEase(Ease.OutCubic).SetUpdate(true);
        }
        if (sidePanelRect != null)
        {
            Vector3 finalPos = sidePanelRect.anchoredPosition;
            sidePanelRect.anchoredPosition = finalPos + PanelHiddenOffset;
            sidePanelRect.DOAnchorPos(finalPos, 0.85f).SetEase(Ease.OutCubic).SetUpdate(true);
        }
        if (titleRect != null)
        {
            Vector3 baseScale = titleRect.localScale;
            titleRect.localScale = baseScale * 0.65f;
            titleRect.DOScale(baseScale, 0.9f).SetEase(Ease.OutBack).SetDelay(0.15f).SetUpdate(true);
        }
        if (animatedButtons != null)
        {
            for (int i = 0; i < animatedButtons.Length; i++)
            {
                var b = animatedButtons[i];
                if (b == null) continue;
                var rt = b.transform as RectTransform;
                var cg = b.GetComponent<CanvasGroup>();
                if (cg == null) cg = b.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0f;
                float delay = 0.35f + i * 0.12f;
                cg.DOFade(1f, 0.4f).SetDelay(delay).SetUpdate(true);
                if (rt != null)
                {
                    Vector3 finalPos = rt.anchoredPosition;
                    rt.anchoredPosition = finalPos + new Vector3(-90f, 0f, 0f);
                    rt.DOAnchorPos(finalPos, 0.45f).SetDelay(delay).SetEase(Ease.OutCubic).SetUpdate(true);
                }
            }
        }
    }

    private void SetupButtonHover()
    {
        if (animatedButtons == null) return;
        foreach (var b in animatedButtons)
        {
            if (b == null) continue;
            HoverScale hover = b.gameObject.GetComponent<HoverScale>();
            if (hover == null) hover = b.gameObject.AddComponent<HoverScale>();
        }
    }
}

public class HoverScale : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
{
    private RectTransform rt;
    private Vector3 baseScale = Vector3.one;

    private void Awake()
    {
        rt = transform as RectTransform;
        if (rt != null) baseScale = rt.localScale;
    }

    public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (rt == null) return;
        rt.DOKill();
        rt.DOScale(baseScale * 1.08f, 0.18f).SetEase(Ease.OutQuad).SetUpdate(true);
    }

    public void OnPointerExit(UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (rt == null) return;
        rt.DOKill();
        rt.DOScale(baseScale, 0.2f).SetEase(Ease.OutQuad).SetUpdate(true);
    }
}
