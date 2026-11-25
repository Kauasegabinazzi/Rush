namespace Rush.Core
{
    public class CoyoteTimer
    {
        private float timeSinceGrounded = float.PositiveInfinity;
        public float TimeSinceGrounded => timeSinceGrounded;

        public void Tick(bool grounded, float deltaTime)
        {
            if (grounded)
                timeSinceGrounded = 0f;
            else
                timeSinceGrounded += deltaTime;
        }

        public bool CanJump(float window) => timeSinceGrounded <= window;

        public void Consume() => timeSinceGrounded = float.PositiveInfinity;
    }
}
