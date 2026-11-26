using UnityEngine;
using Rush.Movement;

namespace Rush.Presentation
{
    public class PlayerAnimator : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private Animator animator;
        [SerializeField, Min(0)] private float crossFadeTime = 0.1f;
        [SerializeField, Min(0)] private float softLandingSpeed = 6f;
        [SerializeField, Min(0)] private float airAnimDelay = 0.12f;
        [SerializeField, Min(0)] private float jumpAnimMinUpSpeed = 6f;
        [SerializeField, Min(0)] private float landAnimMaxSpeed = 3f;

        private static readonly int SpeedParam = Animator.StringToHash("Speed");
        private static readonly int LocomotionState = Animator.StringToHash("Locomotion");
        private static readonly int JumpStartState = Animator.StringToHash("JumpStart");
        private static readonly int AirborneState = Animator.StringToHash("Airborne");
        private static readonly int DiveState = Animator.StringToHash("Dive");
        private static readonly int DashState = Animator.StringToHash("Dash");
        private static readonly int LandState = Animator.StringToHash("Land");
        private static readonly int RollState = Animator.StringToHash("Roll");

        private bool airAnimPlaying;
        private float pendingAirTime = -1f;

        private void Awake()
        {
            if (player == null)
                player = GetComponent<PlayerController>();

            if (animator == null)
                animator = GetComponentInChildren<Animator>();
        }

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

        private void Update()
        {
            animator.SetFloat(SpeedParam, player.Speed, 0.1f, Time.deltaTime);

            if (pendingAirTime >= 0f)
            {
                pendingAirTime += Time.deltaTime;
                if (pendingAirTime >= airAnimDelay)
                    PlayAir(AirborneState);
            }
        }

        private void HandleStateChanged(string state)
        {
            switch (state)
            {
                case "Air":
                    if (player.VerticalSpeed >= jumpAnimMinUpSpeed)
                        PlayAir(JumpStartState);
                    else if (airAnimPlaying)
                        PlayAir(AirborneState);
                    else
                        pendingAirTime = 0f;
                    break;

                case "Dive":
                    PlayAir(DiveState);
                    break;
                case "Dash":
                    PlayAir(DashState);
                    break;
            }
        }

        private void HandleLanded(LandingQuality quality)
        {
            pendingAirTime = -1f;

            if (!airAnimPlaying)
                return;

            airAnimPlaying = false;

            if (quality == LandingQuality.Perfect)
                Play(RollState);
            else if (player.LastImpactSpeed >= softLandingSpeed && player.Speed < landAnimMaxSpeed)
                Play(LandState);
            else
                Play(LocomotionState);
        }

        private void Play(int stateHash)
        {
            animator.CrossFadeInFixedTime(stateHash, crossFadeTime);
        }

        private void PlayAir(int stateHash)
        {
            pendingAirTime = -1f;
            airAnimPlaying = true;
            Play(stateHash);
        }
    }
}
