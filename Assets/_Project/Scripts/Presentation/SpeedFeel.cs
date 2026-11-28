using UnityEngine;
using Rush.Movement;
using Unity.Cinemachine;

namespace Rush.Presentation
{
    public class SpeedFeel : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private CinemachineCamera playerCamera;
        [SerializeField] private ParticleSystem speedLines;

        [Header("Field of view")]
        [SerializeField, Range(30f, 100f)] private float baseFov = 60f;
        [SerializeField, Range(30f, 120f)] private float maxFov = 80f;
        [SerializeField, Min(0)] private float fovStartSpeed = 12f;
        [SerializeField, Min(0)] private float fovFullSpeed = 30f;
        [SerializeField, Min(0.01f)] private float fovSmoothTime = 0.25f;

        [Header("Kicks")]
        [SerializeField] private float dashKick = 10f;
        [SerializeField] private float perfectKick = 5f;
        [SerializeField, Min(0.1f)] private float kickRecovery = 5f;

        [Header("Speed line")]
        [SerializeField, Min(0)] private float linesStartSpeed = 14f;
        [SerializeField, Min(0)] private float linesMaxRate = 80f;

        private float currentFov;
        private float fovVelocity;
        private float kick;

        private void OnEnable()
        {
            player.StateChanged += HandleStateChanged;
            player.Landed += HandleLanded;
        }

        private void OnDisable()
        {
            player.StateChanged -= HandleStateChanged;
            player.Landed -= HandleLanded;
        }

        private void Start() => currentFov = baseFov;

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            float speedT = Mathf.InverseLerp(fovStartSpeed, fovFullSpeed, player.Speed);
            float targetFov = Mathf.Lerp(baseFov, maxFov, speedT);
            currentFov = Mathf.SmoothDamp(currentFov, targetFov, ref fovVelocity, fovSmoothTime);

            kick = Mathf.Lerp(kick, 0f, 1f - Mathf.Exp(-kickRecovery * dt));

            playerCamera.Lens.FieldOfView = currentFov + kick;

            UpdateSpeedLines();
        }

        private void UpdateSpeedLines()
        {
            float t = Mathf.InverseLerp(linesStartSpeed, fovFullSpeed, player.Speed);

            ParticleSystem.EmissionModule emission = speedLines.emission;
            emission.rateOverTime = t * linesMaxRate;
        }

        private void HandleStateChanged(string state)
        {
            if (state == "Dash")
                kick += dashKick;
        }

        private void HandleLanded(LandingQuality quality)
        {
            if (quality == LandingQuality.Perfect)
                kick += perfectKick;
        }
    }
}
