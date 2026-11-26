namespace Rush.Movement
{
    public class GroundedState : MovementState
    {
        public GroundedState(PlayerController player) : base(player) { }

        public override string Name => "Grounded";

        public override void Enter()
        {
            player.Land();
            player.HasAirDash = true;
            player.IsJumping = false;
            player.VerticalSpeed = PlayerController.GroundStickSpeed;
        }

        public override void Tick(float dt)
        {
            player.ApplyRunning(dt);
            player.ApplySlopeGravity(dt);

            player.VerticalSpeed = player.SlopeVerticalSpeed() + PlayerController.GroundStickSpeed;

            if (player.TryJump())
            {
                player.ChangeState(player.Air);
                return;
            }

            if (player.TryDash())
            {
                player.ChangeState(player.Dash);
                return;
            }

            if (!player.IsGrounded)
                player.ChangeState(player.Air);
        }

        public override void AfterMove()
        {
            if (!player.IsGrounded && player.VerticalSpeed <= 0f)
                player.TrySnapToGround();
        }
    }
}
