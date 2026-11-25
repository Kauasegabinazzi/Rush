using UnityEngine;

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
            controller.Move(velocity * dt);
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
            if (controller.isGrounded && verticalSpeed < 0f)
            {
                verticalSpeed = -2f;
            }
            else
            {
                verticalSpeed += settings.Gravity * dt;
            }
        }

        private void RotateTowardMovement(float dt)
        {
            if (planarVelocity.sqrMagnitude < 0.01f)
                return;

            Quaternion targetRotation = Quaternion.LookRotation(planarVelocity, Vector3.up);

            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, settings.TurnSpeed * dt);
        }

    }
}
