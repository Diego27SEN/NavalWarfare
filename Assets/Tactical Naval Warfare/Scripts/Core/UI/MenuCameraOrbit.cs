using UnityEngine;
using Unity.Cinemachine;

[ExecuteAlways]
public class MenuCameraOrbit : MonoBehaviour
{
    [SerializeField] private CinemachineOrbitalFollow orbitalFollow;
    [SerializeField] private float degreesPerSecond = 6f;

    private void Awake()
    {
        if (orbitalFollow == null)
            orbitalFollow = GetComponent<CinemachineOrbitalFollow>();
    }

    private void Update()
    {
        if (orbitalFollow == null) return;

        if (!Application.isPlaying)
        {
            if (orbitalFollow.HorizontalAxis.Value == 0f)
            {
                orbitalFollow.HorizontalAxis.Value = 45f;
                orbitalFollow.VerticalAxis.Value = 22f;
            }
            return;
        }

        var axis = orbitalFollow.HorizontalAxis;
        axis.Value += degreesPerSecond * Time.deltaTime;
        if (axis.Value > 180f) axis.Value -= 360f;
        orbitalFollow.HorizontalAxis = axis;
    }
}
