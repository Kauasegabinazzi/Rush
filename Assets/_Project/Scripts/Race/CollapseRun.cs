using UnityEngine;
using Rush.Core;
using Rush.Movement;

namespace Rush.Race
{
    public class CollapseRun : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private Transform[] waypoints;

        [Header("Wave")]
        [SerializeField] private float waveStartPosition = -15f;
        [SerializeField, Min(0)] private float waveStartSpeed = 6f;
        [SerializeField, Min(0)] private float waveAcceleration = 0.4f;
        [SerializeField, Min(0)] private float waveMaxSpeed = 14f;

        private TrackPath path;
        private CollapseWave wave;

        public float PathLength => path.Length;
        public float PlayerProgress { get; private set; }
        public float WaveProgress => wave.Position;
        public float WaveSpeed => wave.Speed;

        public float Gap => PlayerProgress - WaveProgress;
        public bool Caught { get; private set; }

        public void Awake()
        {
            path = new TrackPath(GetWaypointPositions());
            wave = new CollapseWave(waveStartPosition, waveStartSpeed, waveAcceleration, waveMaxSpeed);
        }

        private void Update()
        {
            if (Caught)
                return;

            wave.Tick(Time.deltaTime);
            PlayerProgress = path.ProgressOf(player.transform.position);

            if (wave.HasCaught(PlayerProgress))
            {
                Caught = true;
                Debug.Log("Caught by the collapse!");
            }
        }

        private Vector3[] GetWaypointPositions()
        {
            var positions = new Vector3[waypoints.Length];

            for (int i = 0; i < waypoints.Length; i++)
                positions[i] = waypoints[i].position;

            return positions;
        }

        private void OnDrawGizmos()
        {
            if (waypoints == null || waypoints.Length < 2)
                return;

            Gizmos.color = Color.cyan;
            for (int i = 0; i < waypoints.Length - 1; i++)
            {
                if (waypoints[i] != null && waypoints[i + 1] != null)
                    Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
            }

            if (Application.isPlaying && wave != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawSphere(path.PointAt(wave.Position) + Vector3.up, 1f);
            }
        }
    }
}
