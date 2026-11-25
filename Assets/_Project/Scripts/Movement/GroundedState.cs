namespace Rush.Movement
{
    public class GroundedState : MovementState
    {
        public GroundedState(PlayerController player) : base(player) { }

        public override string Name => "Grounded";

        public override void Enter()
        {
            player.IsJumping = false;
            player.VerticalSpeed = -2f;
        }

        public override void Tick(float dt)
        {
            player.ApplyRunning(dt);
            player.VerticalSpeed = -2f;

            if (player.TryJump())
            {
                player.ChangeState(player.Air);
                return;
            }

            if (!player.IsGrounded)
                player.ChangeState(player.Air);
        }
    }
}
