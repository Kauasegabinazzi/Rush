using UnityEngine;
using Rush.Core;

namespace Rush.Movement
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private MovementSettings settings;
        [SerializeField] private Transform cameraTransform;

        internal const float GroundStickSpeed = -2f;

        private CharacterController controller;
        private RushControls controls;
        private readonly CoyoteTimer coyote = new CoyoteTimer();
        private readonly InputBuffer jumpBuffer = new InputBuffer();
        private readonly InputBuffer diveBuffer = new InputBuffer();
        private readonly InputBuffer dashBuffer = new InputBuffer();
        private readonly DashMeter dashMeter = new DashMeter();

        private GroundedState groundedState;
        private AirState airState;
        private DiveState diveState;
        private DashState dashState;
        private MovementState currentState;

        public float Speed => PlanarVelocity.magnitude;
        public bool IsGrounded => controller.isGrounded;
        public Vector3 GroundNormal { get; private set; } = Vector3.up;
        public float GroundAngle => Vector3.Angle(GroundNormal, Vector3.up);
        public float VerticalSpeed { get; internal set; }
        public string StateName => currentState == null ? "-" : currentState.Name;
        public LandingQuality LastLanding { get; private set; } = LandingQuality.None;
        public float LastImpactSpeed { get; private set; }
        public float DashCharge => dashMeter.Value;
        public event System.Action<string> StateChanged;
        public event System.Action<LandingQuality> Landed;

        internal MovementSettings Settings => settings;
        internal Vector3 PlanarVelocity { get; set; }
        internal bool IsJumping { get; set; }
        internal Vector3 MoveDirection { get; private set; }
        internal bool JumpHeld { get; private set; }
        internal bool DiveHeld { get; private set; }
        internal DiveState Dive => diveState;
        internal DashState Dash => dashState;
        internal bool HasMoveInput => MoveDirection.sqrMagnitude > 0.0001f;
        internal GroundedState Ground => groundedState;
        internal AirState Air => airState;


        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            controls = new RushControls();

            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;

            groundedState = new GroundedState(this);
            airState = new AirState(this);
            diveState = new DiveState(this);
            dashState = new DashState(this);
            ChangeState(airState);
        }

        private void OnEnable() => controls.Player.Enable();
        private void OnDisable() => controls.Player.Disable();
        private void OnDestroy() => controls.Dispose();

        private void Update()
        {
            float dt = Time.deltaTime;

            ReadInput(dt);

            UpdateDashMeter(dt);

            currentState.Tick(dt);
            RotateTowardMovement(dt);

            Vector3 velocity = PlanarVelocity + Vector3.up * VerticalSpeed;
            CollisionFlags hits = controller.Move(velocity * dt);

            if ((hits & CollisionFlags.Above) != 0 && VerticalSpeed > 0f)
                VerticalSpeed = 0f;

            currentState.AfterMove();

            if (!controller.isGrounded)
                GroundNormal = Vector3.up;
        }

        internal void ChangeState(MovementState next)
        {
            if (next == currentState)
                return;

            currentState?.Exit();
            currentState = next;
            currentState.Enter();
            StateChanged?.Invoke(currentState.Name);
        }

        internal void ApplyRunning(float dt)
        {
            float speed = PlanarVelocity.magnitude;

            if (!HasMoveInput)
            {
                PlanarVelocity = Vector3.MoveTowards(PlanarVelocity, Vector3.zero, settings.Deceleration * dt);
            }
            else if (speed <= settings.MaxSpeed)
            {
                Vector3 targetVelocity = MoveDirection * settings.MaxSpeed;
                PlanarVelocity = Vector3.MoveTowards(PlanarVelocity, targetVelocity, settings.Acceleration * dt);
            }
            else
            {
                Vector3 direction = PlanarVelocity / speed;

                bool braking = Vector3.Dot(direction, MoveDirection) < 0f;
                float drag = braking ? settings.Deceleration : settings.OverspeedDrag;

                direction = Vector3.RotateTowards(direction, MoveDirection.normalized, settings.OverspeedTurnSpeed * Mathf.Deg2Rad * dt, 0f);

                speed = Mathf.MoveTowards(speed, settings.MaxSpeed, drag * dt);

                PlanarVelocity = direction * speed;
            }
        }

        internal bool TryJump()
        {
            if (!jumpBuffer.HasPress(settings.JumpBufferTime) || !coyote.CanJump(settings.CoyoteTime))
                return false;

            VerticalSpeed = settings.JumpVelocity;
            IsJumping = true;
            coyote.Consume();
            jumpBuffer.Consume();
            return true;
        }

        internal void ApplyGravity(float dt)
        {
            float multiplier = VerticalSpeed < 0f ? settings.FallGravityMultiplier : 1f;
            VerticalSpeed += settings.Gravity * multiplier * dt;
        }

        internal void ApplyDive(float dt)
        {
            VerticalSpeed = Mathf.MoveTowards(VerticalSpeed, -settings.DiveSpeed, settings.DiveAcceleration * dt);
        }

        internal void ApplySlopeGravity(float dt)
        {
            if (!HasMoveInput)
                return;

            Vector3 slopeGravity = Vector3.ProjectOnPlane(Vector3.up * settings.Gravity, GroundNormal);

            slopeGravity.y = 0f;

            PlanarVelocity += slopeGravity * settings.SlopeGravityMultiplier * dt;
            PlanarVelocity = Vector3.ClampMagnitude(PlanarVelocity, settings.MaxSlopeSpeed);
        }

        internal float SlopeVerticalSpeed()
        {
            Vector3 n = GroundNormal;

            if (n.y < 0.01f)
                return 0f;

            return -(PlanarVelocity.x * n.x + PlanarVelocity.z * n.z) / n.y;
        }

        internal bool TrySnapToGround()
        {
            float radius = controller.radius * 0.9f;
            Vector3 origin = transform.position + controller.center + Vector3.down * (controller.height * 0.5f - controller.radius);

            if (!Physics.SphereCast(origin, radius, Vector3.down, out RaycastHit hit, settings.SnapDistance, settings.GroundLayers, QueryTriggerInteraction.Ignore))
                return false;

            if (Vector3.Angle(hit.normal, Vector3.up) > controller.slopeLimit)
                return false;

            controller.Move(Vector3.down * (hit.distance + controller.skinWidth));
            GroundNormal = hit.normal;
            return true;
        }

        internal void Land()
        {
            LastImpactSpeed = -VerticalSpeed;

            bool perfect = diveBuffer.HasPress(settings.PerfectLandingWindow);
            diveBuffer.Consume();

            if (perfect)
            {
                Vector3 direction = PlanarVelocity.sqrMagnitude > 0.01f ? PlanarVelocity.normalized : transform.forward;

                float newSpeed = Mathf.Min(PlanarVelocity.magnitude + settings.PerfectLandingBoost, settings.MaxSlopeSpeed);

                PlanarVelocity = direction * newSpeed;
                LastLanding = LandingQuality.Perfect;

                dashMeter.Fill(settings.DashPerfectFill);
            }
            else if (LastImpactSpeed > settings.HardLandingSpeed)
            {
                PlanarVelocity *= settings.HardLandingSpeedKeep;
                LastLanding = LandingQuality.Hard;
                dashMeter.Drain(settings.DashHardLandingDrain);
            }
            else
            {
                LastLanding = LandingQuality.Normal;
            }

            Landed?.Invoke(LastLanding);
        }

        internal bool TryDash()
        {
            if (!dashBuffer.HasPress(settings.JumpBufferTime))
                return false;

            if (!dashMeter.TrySpend())
                return false;

            dashBuffer.Consume();
            return true;
        }

        private void ReadInput(float dt)
        {
            MoveDirection = GetCameraRelativeInput();
            JumpHeld = controls.Player.Jump.IsPressed();
            DiveHeld = controls.Player.Dive.IsPressed();
            jumpBuffer.Tick(controls.Player.Jump.WasPressedThisFrame(), dt);
            diveBuffer.Tick(controls.Player.Dive.WasPressedThisFrame(), dt);
            dashBuffer.Tick(controls.Player.Dash.WasPressedThisFrame(), dt);
            coyote.Tick(controller.isGrounded, dt);
        }

        private Vector3 GetCameraRelativeInput()
        {
            Vector2 input = controls.Player.Move.ReadValue<Vector2>();
            input = Vector2.ClampMagnitude(input, 1f);

            if (cameraTransform == null)
                return new Vector3(input.x, 0f, input.y);

            Vector3 forward = cameraTransform.forward;
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = cameraTransform.right;
            right.y = 0f;
            right.Normalize();

            return forward * input.y + right * input.x;
        }

        private void RotateTowardMovement(float dt)
        {
            if (PlanarVelocity.sqrMagnitude < 0.01f)
                return;

            Quaternion targetRotation = Quaternion.LookRotation(PlanarVelocity, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, settings.TurnSpeed * dt);
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            float bottomSphereY = transform.position.y + controller.center.y - controller.height * 0.5f + controller.radius;

            if (hit.point.y <= bottomSphereY)
                GroundNormal = hit.normal;
        }

        private void UpdateDashMeter(float dt)
        {
            if (currentState == dashState)
                return;

            if (Speed >= settings.DashFillSpeed)
                dashMeter.Fill(settings.DashFillPerSecond * dt);
            else if (Speed < settings.DashSlowSpeed)
                dashMeter.Drain(settings.DashDrainPerSecond * dt);
        }

        public void Freeze()
        {
            PlanarVelocity = Vector3.zero;
            VerticalSpeed = 0f;
            enabled = false;
        }

        public void Respawn(Vector3 position, Quaternion rotation)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = true;

            PlanarVelocity = Vector3.zero;
            VerticalSpeed = 0f;
            IsJumping = false;
            dashMeter.Clear();

            enabled = true;
            ChangeState(airState);
        }
    }
}
