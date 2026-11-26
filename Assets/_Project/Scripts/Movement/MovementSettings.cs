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

        [Header("Momentum")]
        [SerializeField, Range(0f, 3f)] private float slopeGravityMultiplier = 1f;
        [SerializeField, Min(0)] private float overspeedDrag = 4f;
        [SerializeField, Min(0)] private float overspeedTurnSpeed = 180f;
        [SerializeField, Min(0)] private float maxSlopeSpeed = 40f;

        [Header("Ground Snap")]
        [SerializeField, Range(0f, 2f)] private float snapDistance = 0.6f;
        [SerializeField] private LayerMask groundLayers = ~0;

        [Header("Dive")]
        [SerializeField, Min(0)] private float diveSpeed = 45f;
        [SerializeField, Min(0)] private float diveAcceleration = 150f;

        [Header("Landing")]
        [SerializeField, Range(0f, 0.5f)] private float perfectLandingWindow = 0.2f;
        [SerializeField, Min(0)] private float perfectLandingBoost = 5f;
        [SerializeField, Min(0)] private float hardLandingSpeed = 28f;
        [SerializeField, Range(0f, 1f)] private float hardLandingSpeedKeep = 0.6f;

        [Header("Dash")]
        [SerializeField, Min(0)] private float dashSpeed = 30f;
        [SerializeField, Range(0.05f, 0.5f)] private float dashDuration = 0.18f;
        [SerializeField, Min(0)] private float dashExitSpeed = 16f;

        [Header("Dash Energy")]
        [SerializeField, Min(0)] private float dashFillSpeed = 11.5f;
        [SerializeField, Range(0f, 1f)] private float dashFillPerSecond = 0.17f;
        [SerializeField, Range(0f, 1f)] private float dashPerfectFill = 0.34f;

        [SerializeField, Min(0)] private float dashSlowSpeed = 6f;
        [SerializeField, Range(0f, 1f)] private float dashDrainPerSecond = 0.1f;
        [SerializeField, Range(0f, 1f)] private float dashHardLandingDrain = 0.34f;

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

        public float SlopeGravityMultiplier => slopeGravityMultiplier;
        public float OverspeedDrag => overspeedDrag;
        public float OverspeedTurnSpeed => overspeedTurnSpeed;
        public float MaxSlopeSpeed => maxSlopeSpeed;

        public float SnapDistance => snapDistance;
        public LayerMask GroundLayers => groundLayers;
        public float DiveSpeed => diveSpeed;
        public float DiveAcceleration => diveAcceleration;

        public float PerfectLandingWindow => perfectLandingWindow;
        public float PerfectLandingBoost => perfectLandingBoost;
        public float HardLandingSpeed => hardLandingSpeed;
        public float HardLandingSpeedKeep => hardLandingSpeedKeep;

        public float DashSpeed => dashSpeed;
        public float DashDuration => dashDuration;
        public float DashExitSpeed => dashExitSpeed;

        public float DashFillSpeed => dashFillSpeed;
        public float DashFillPerSecond => dashFillPerSecond;
        public float DashPerfectFill => dashPerfectFill;
        public float DashSlowSpeed => dashSlowSpeed;
        public float DashDrainPerSecond => dashDrainPerSecond;
        public float DashHardLandingDrain => dashHardLandingDrain;

        public float JumpVelocity => Mathf.Sqrt(2f * Mathf.Abs(gravity) * jumpHeight);
    }
}
