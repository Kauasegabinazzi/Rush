namespace Rush.Movement
{
    public class DiveState : MovementState
    {
        public DiveState(PlayerController player) : base(player) { }

        public override string Name => "Dive";

        public override void Enter()
        {
            player.IsJumping = false;

            if (player.VerticalSpeed > 0f)
                player.VerticalSpeed = 0f;
        }

        public override void Tick(float dt)
        {
            if (player.TryDash())
            {
                player.ChangeState(player.Dash);
                return;
            }

            player.ApplyRunning(dt);
            player.ApplyDive(dt);

            if (player.IsGrounded)
            {
                player.ChangeState(player.Ground);
                return;
            }

            if (!player.DiveHeld)
                player.ChangeState(player.Air);
        }
    }
}
