using UnityEngine;
using Rush.Movement;
using Rush.Race;
using Unity.Cinemachine;

namespace Rush.Presentation
{
    public class ImpactEffects : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private CollapseRun run;
        [SerializeField] private CinemachineImpulseSource impulse;

        [Header("Particles")]
        [SerializeField] private ParticleSystem dust;
        [SerializeField] private ParticleSystem sparks;
        [SerializeField, Min(0)] private float dustMinImpact = 8f;
        [SerializeField, Min(0)] private int landDust = 12;
        [SerializeField, Min(0)] private int hardDust = 30;
        [SerializeField, Min(0)] private int perfectSparks = 25;
        [SerializeField, Min(0)] private int dashSparks = 15;

        [Header("Trail")]
        [SerializeField] private TrailRenderer trail;
        [SerializeField, Min(0)] private float trailSpeed = 14f;

        [Header("Camera shake")]
        [SerializeField, Min(0)] private float perfectShake = 0.3f;
        [SerializeField, Min(0)] private float hardShake = 0.8f;
        [SerializeField, Min(0)] private float caughtShake = 1.5f;

        private bool dashing;

        private void OnEnable()
        {
            player.StateChanged += HandleStateChanged;
            player.Landed += HandleLanded;
            run.RunStarted += HandleRunStarted;
            run.RunEnded += HandleRunEnded;
        }

        private void OnDisable()
        {
            player.StateChanged -= HandleStateChanged;
            player.Landed -= HandleLanded;
            run.RunStarted -= HandleRunStarted;
            run.RunEnded -= HandleRunEnded;
        }

        private void Update()
        {
            trail.emitting = dashing || player.Speed >= trailSpeed;
        }

        private void HandleStateChanged(string state)
        {
            dashing = state == "Dash";

            if (dashing)
                sparks.Emit(dashSparks);
        }

        private void HandleLanded(LandingQuality quality)
        {
            switch (quality)
            {
                case LandingQuality.Perfect:
                    sparks.Emit(perfectSparks);
                    dust.Emit(landDust);
                    impulse.GenerateImpulseWithForce(perfectShake);
                    break;
                case LandingQuality.Hard:
                    dust.Emit(hardDust);
                    impulse.GenerateImpulseWithForce(hardShake);
                    break;
                default:
                    if (player.LastImpactSpeed >= dustMinImpact)
                        dust.Emit(landDust);
                    break;
            }
        }

        private void HandleRunStarted()
        {
            trail.Clear();
            dashing = false;
        }

        private void HandleRunEnded(RunEnd end)
        {
            if (end == RunEnd.Caught)
                impulse.GenerateImpulseWithForce(caughtShake);
        }
    }
}
