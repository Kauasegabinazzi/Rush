using UnityEngine;

namespace Rush.Race
{
    public class CollapsePiece : MonoBehaviour
    {
        [SerializeField, Min(0)] private float shakeTime = 0.35f;
        [SerializeField, Min(0)] private float shakeAmount = 0.08f;
        [SerializeField, Min(0)] private float fallGravity = 25f;
        [SerializeField, Min(1)] private float hideDepth = 40f;

        private enum Phase { Idle, Shaking, Falling }

        private Phase phase = Phase.Idle;
        private float timer;
        private float fallSpeed;
        private Vector3 tumble;
        private Vector3 startPosition;
        private Quaternion startRotation;

        public float Progress { get; set; }

        private void Awake()
        {
            startPosition = transform.position;
            startRotation = transform.rotation;
        }

        public void Collapse()
        {
            if (phase != Phase.Idle)
                return;

            phase = Phase.Shaking;
            timer = 0f;
        }

        public void ResetPiece()
        {
            phase = Phase.Idle;
            fallSpeed = 0f;
            transform.SetPositionAndRotation(startPosition, startRotation);
            gameObject.SetActive(true);
        }

        private void Update()
        {
            switch (phase)
            {
                case Phase.Shaking:
                    timer += Time.deltaTime;
                    transform.position = startPosition + Random.insideUnitSphere * shakeAmount;

                    if (timer >= shakeTime)
                    {
                        transform.position = startPosition;
                        tumble = Random.onUnitSphere * Random.Range(20f, 60f);
                        phase = Phase.Falling;
                    }
                    break;
                case Phase.Falling:
                    fallSpeed += fallGravity * Time.deltaTime;
                    transform.position += Vector3.down * fallSpeed * Time.deltaTime;
                    transform.Rotate(tumble * Time.deltaTime, Space.World);

                    if (startPosition.y - transform.position.y > hideDepth)
                        gameObject.SetActive(false);
                    break;
            }
        }
    }
}
