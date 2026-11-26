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

        private static readonly int SpeedParam = Animator.StringToHash("Speed");
        private static readonly int LocomotionState = Animator.StringToHash("Locomotion");
        private static readonly int JumpStartState = Animator.StringToHash("JumpStart");
        private static readonly int AirborneState = Animator.StringToHash("Airborne");
        private static readonly int DiveState = Animator.StringToHash("Dive");
        private static readonly int DashState = Animator.StringToHash("Dash");
        private static readonly int LandState = Animator.StringToHash("Land");
        private static readonly int RollState = Animator.StringToHash("Roll");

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
        }

        private void HandleStateChanged(string state)
        {
            switch (state)
            {
                case "Air":
                    Play(player.VerticalSpeed > 0f ? JumpStartState : AirborneState);
                    break;
                case "Dive":
                    Play(DiveState);
                    break;
                case "Dash":
                    Play(DashState);
                    break;
            }
        }

        private void HandleLanded(LandingQuality quality)
        {
            if (quality == LandingQuality.Perfect)
                Play(RollState);
            else if (player.LastImpactSpeed >= softLandingSpeed)
                Play(LandState);
            else
                Play(LocomotionState);
        }

        private void Play(int stateHash)
        {
            animator.CrossFadeInFixedTime(stateHash, crossFadeTime);
        }
    }
}
