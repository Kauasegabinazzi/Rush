using UnityEngine;

namespace Rush.Movement
{
    public class DashState : MovementState
    {
        private Vector3 direction;
        private float entrySpeed;
        private float timer;
        private bool startedOnGround;

        public DashState(PlayerController player) : base(player) { }

        public override string Name => "Dash";

        public override void Enter()
        {
            timer = 0f;
            startedOnGround = player.IsGrounded;
            entrySpeed = player.PlanarVelocity.magnitude;
            player.IsJumping = false;

            direction = player.HasMoveInput ? player.MoveDirection.normalized : player.transform.forward;
        }

        public override void Tick(float dt)
        {
            timer += dt;

            player.PlanarVelocity = direction * player.Settings.DashSpeed;
            player.VerticalSpeed = startedOnGround ? PlayerController.GroundStickSpeed : 0f;

            if (player.TryJump())
            {
                player.ChangeState(player.Air);
                return;
            }

            if (timer >= player.Settings.DashDuration)
                player.ChangeState(player.IsGrounded ? player.Ground : player.Air);
        }

        public override void Exit()
        {
            float exitSpeed = Mathf.Max(entrySpeed, player.Settings.DashExitSpeed);
            player.PlanarVelocity = direction * exitSpeed;
        }
    }
}
