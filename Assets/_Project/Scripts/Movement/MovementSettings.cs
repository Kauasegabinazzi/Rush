using UnityEngine;

namespace Rush.Movement
{
    [CreateAssetMenu(fileName = "MovementSetting", menuName = "Rush/Movement Settings")]

    public class MovementSettings : ScriptableObject
    {
        [Header("Ground")]
        [SerializeField, Min(0)] private float maxSpeed = 12f;
        [SerializeField, Min(0)] private float acceleration = 60f;
        [SerializeField, Min(0)] private float deceleration = 50f;
        [SerializeField, Min(0)] private float turnSpeed = 720f;

        [Header("Jump")]
        [SerializeField, Min(0)] private float jumpHeight = 2.2f;
        [SerializeField, Range(-100f, 0f)] private float gravity = -30f;
        [SerializeField, Min(1)] private float fallGravityMultiplier = 1.8f;
        [SerializeField, Range(0f, 1f)] private float jumpCutMultiplier = 0.5f;

        [Header("Forgiveness")]
        [SerializeField, Range(0f, 0.3f)] private float coyoteTime = 0.1f;
        [SerializeField, Range(0f, 0.3f)] private float jumpBufferTime = 0.15f;

        public float MaxSpeed => maxSpeed;
        public float Acceleration => acceleration;
        public float Deceleration => deceleration;
        public float TurnSpeed => turnSpeed;
        public float JumpHeight => jumpHeight;
        public float Gravity => gravity;
        public float FallGravityMultiplier => fallGravityMultiplier;
        public float JumpCutMultiplier => jumpCutMultiplier;

        public float CoyoteTime => coyoteTime;
        public float JumpBufferTime => jumpBufferTime;

        public float JumpVelocity => Mathf.Sqrt(2f * Mathf.Abs(gravity) * jumpHeight);
    }
}
