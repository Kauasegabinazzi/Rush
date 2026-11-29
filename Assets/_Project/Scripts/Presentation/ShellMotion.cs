using UnityEngine;
using Rush.Movement;

namespace Rush.Presentation
{
    public class ShellMotion : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private Transform model;

        [Header("Dash spin")]
        [SerializeField] private float spinSpeed = 1440f;
        [SerializeField, Min(0.01f)] private float spinReturnTime = 0.15f;

        [Header("Squash & stretch")]
        [SerializeField] private float jumpStretch = 0.35f;
        [SerializeField] private float maxLandSquash = 0.45f;
        [SerializeField, Min(1)] private float fullSquashImpact = 30f;
        [SerializeField, Min(0)] private float minJumpUpSpeed = 6f;
        [SerializeField, Min(0)] private float springStiffness = 300f;
        [SerializeField, Min(0)] private float springDamping = 12f;

        private bool spinning;
        private float spinAngle;
        private float spinReturnVelocity;

        private float squash;
        private float squashVelocity;

        private void Awake()
        {
            if (player == null)
                player = GetComponent<PlayerController>();
        }

        private void OnEnable()
        {
            player.StateChanged += HandleStateChanged;
            player.Landed += HandleLanded;
        }

        private void OnDisable()
        {
            player.StateChanged -= HandleStateChanged;
            player.Landed -= HandleLanded;
        }

        private void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            UpdateSpin(dt);
            UpdateSquash(dt);

            float height = Mathf.Max(0.1f, 1f + squash);
            float width = 1f / Mathf.Sqrt(height);

            model.localScale = new Vector3(width, height, width);
            model.localRotation = Quaternion.Euler(0f, spinAngle, 0f);
        }

        private void UpdateSpin(float dt)
        {
            if (spinning)
            {
                spinAngle = (spinAngle + spinSpeed * dt) % 360f;
            }
            else
            {
                spinAngle = Mathf.SmoothDampAngle(spinAngle, 0f, ref spinReturnVelocity, spinReturnTime);
            }
        }

        private void UpdateSquash(float dt)
        {
            float force = -springStiffness * squash - springDamping * squashVelocity;
            squashVelocity += force * dt;
            squash += squashVelocity * dt;
        }

        private void Kick(float amount)
        {
            squash = amount;
            squashVelocity = 0f;
        }

        private void HandleStateChanged(string state)
        {
            spinning = state == "Dash";

            if (state == "Air" && player.VerticalSpeed >= minJumpUpSpeed)
                Kick(jumpStretch);
        }

        private void HandleLanded(LandingQuality quality)
        {
            float strength = Mathf.Clamp01(player.LastImpactSpeed / fullSquashImpact);
            Kick(-maxLandSquash * strength);
        }
    }
}
