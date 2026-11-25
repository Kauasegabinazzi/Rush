namespace Rush.Core
{
    public class InputBuffer
    {
        private float timeSincePressed = float.PositiveInfinity;
        public float TimeSincePressed => timeSincePressed;

        public void Tick(bool pressedThisFrame, float deltaTime)
        {
            if (pressedThisFrame)
                timeSincePressed = 0f;
            else
                timeSincePressed += deltaTime;
        }

        public bool HasPress(float window) => timeSincePressed <= window;
        public void Consume() => timeSincePressed = float.PositiveInfinity;
    }
}
