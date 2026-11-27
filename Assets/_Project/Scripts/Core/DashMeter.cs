namespace Rush.Core
{
    public class DashMeter
    {
        public float Value { get; private set; }
        public bool IsFull => Value >= 1f;

        public void Fill(float amount) => Value = Clamp01(Value + amount);

        public void Drain(float amount) => Value = Clamp01(Value - amount);

        public void Clear() => Value = 0f;

        public bool TrySpend()
        {
            if (!IsFull)
                return false;

            Value = 0f;
            return true;
        }

        private static float Clamp01(float value) => System.Math.Max(0f, System.Math.Min(1f, value));
    }
}
