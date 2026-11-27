namespace Rush.Core
{
    public class CollapseWave
    {
        private readonly float acceleration;
        private readonly float maxSpeed;

        public float Position { get; private set; }
        public float Speed { get; private set; }

        public CollapseWave(float startPosition, float startSpeed, float acceleration, float maxSpeed)
        {
            Position = startPosition;
            Speed = startSpeed;
            this.acceleration = acceleration;
            this.maxSpeed = maxSpeed;
        }

        public void Tick(float deltaTime)
        {
            Speed = System.Math.Min(Speed + acceleration * deltaTime, maxSpeed);
            Position += Speed * deltaTime;
        }

        public bool HasCaught(float playerProgress) => Position >= playerProgress;
    }
}
