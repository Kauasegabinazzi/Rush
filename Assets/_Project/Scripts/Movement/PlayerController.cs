using UnityEngine;
using Rush.Core;

namespace Rush.Movement
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private MovementSettings settings;
        [SerializeField] private Transform cameraTransform;

        private CharacterController controller;
        private RushControls controls;
        private Vector3 planarVelocity;
        private float verticalSpeed;

        public float Speed => planarVelocity.magnitude;
        public bool IsGrounded => controller.isGrounded;

        public Vector3 GroundNormal { get; private set; } = Vector3.up;
        public float GroundAngle => Vector3.Angle(GroundNormal, Vector3.up);
        public float VerticalSpeed => verticalSpeed;
        private bool isJumping;

        private readonly CoyoteTimer coyote = new CoyoteTimer();

        private readonly InputBuffer jumpBuffer = new InputBuffer();

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            controls = new RushControls();

            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;
        }

        private void OnEnable() => controls.Player.Enable();
        private void OnDisable() => controls.Player.Disable();

        private void OnDestroy() => controls.Dispose();

        private void Update()
        {
            float dt = Time.deltaTime;

            Vector3 moveDirection = GetCameraRelativeInput();
            UpdatePlanarVelocity(moveDirection, dt);
            UpdateVerticalSpeed(dt);
            RotateTowardMovement(dt);

            Vector3 velocity = planarVelocity + Vector3.up * verticalSpeed;

            CollisionFlags hits = controller.Move(velocity * dt);

            if ((hits & CollisionFlags.Above) != 0 && verticalSpeed > 0f)
                verticalSpeed = 0f;

            if (!controller.isGrounded)
                GroundNormal = Vector3.up;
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

        private void UpdatePlanarVelocity(Vector3 moveDirection, float dt)
        {
            bool hasInput = moveDirection.sqrMagnitude > 0.0001f;

            Vector3 targetVelocity = moveDirection * settings.MaxSpeed;

            float rate = hasInput ? settings.Acceleration : settings.Deceleration;

            planarVelocity = Vector3.MoveTowards(planarVelocity, targetVelocity, rate * dt);
        }

        private void UpdateVerticalSpeed(float dt)
        {
            bool grounded = controller.isGrounded;

            bool jumpPressed = controls.Player.Jump.WasPressedThisFrame();
            bool jumpHeld = controls.Player.Jump.IsPressed();

            if (grounded && verticalSpeed < 0f)
            {
                verticalSpeed = -2f;
                isJumping = false;
            }

            coyote.Tick(grounded, dt);

            jumpBuffer.Tick(jumpPressed, dt);

            if (jumpBuffer.HasPress(settings.JumpBufferTime) && coyote.CanJump(settings.CoyoteTime))
            {
                verticalSpeed = settings.JumpVelocity;
                isJumping = true;
                coyote.Consume();
                jumpBuffer.Consume();
            }

            if (isJumping && verticalSpeed > 0f && !jumpHeld)
            {
                verticalSpeed *= settings.JumpCutMultiplier;
                isJumping = false;
            }

            if (verticalSpeed <= 0f)
                isJumping = false;

            if (!grounded || verticalSpeed > 0f)
            {
                float multiplier = verticalSpeed < 0f ? settings.FallGravityMultiplier : 1f;
                verticalSpeed += settings.Gravity * multiplier * dt;
            }
        }

        private void RotateTowardMovement(float dt)
        {
            if (planarVelocity.sqrMagnitude < 0.01f)
                return;

            Quaternion targetRotation = Quaternion.LookRotation(planarVelocity, Vector3.up);

            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, settings.TurnSpeed * dt);
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            float bottomSphereY = transform.position.y + controller.center.y - controller.height * 0.5f + controller.radius;

            if (hit.point.y <= bottomSphereY)
                GroundNormal = hit.normal;
        }

    }
}
