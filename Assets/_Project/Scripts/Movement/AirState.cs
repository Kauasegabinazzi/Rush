namespace Rush.Movement
{
    public class AirState : MovementState
    {
        public AirState(PlayerController player) : base(player) { }

        public override string Name => "Air";

        public override void Tick(float dt)
        {
            if (player.DiveHeld)
            {
                player.ChangeState(player.Dive);
                return;
            }

            if (player.TryDash())
            {
                player.ChangeState(player.Dash);
                return;
            }

            player.ApplyRunning(dt);

            player.TryJump();

            if (player.IsJumping && player.VerticalSpeed > 0f && !player.JumpHeld)
            {
                player.VerticalSpeed *= player.Settings.JumpCutMultiplier;
                player.IsJumping = false;
            }

            if (player.VerticalSpeed <= 0f)
                player.IsJumping = false;

            player.ApplyGravity(dt);

            if (player.IsGrounded && player.VerticalSpeed <= 0f)
                player.ChangeState(player.Ground);
        }
    }
}
