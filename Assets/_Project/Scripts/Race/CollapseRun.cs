using UnityEngine;
using Rush.Core;
using Rush.Movement;
using System.Collections.Generic;

namespace Rush.Race
{
    public class CollapseRun : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private float killHeight = -10f;

        [Header("Wave")]
        [SerializeField] private float waveStartPosition = -15f;
        [SerializeField, Min(0)] private float waveStartSpeed = 6f;
        [SerializeField, Min(0)] private float waveAcceleration = 0.4f;
        [SerializeField, Min(0)] private float waveMaxSpeed = 14f;

        private TrackPath path;
        private CollapseWave wave;
        private RushControls controls;
        private Vector3 spawnPosition;
        private Quaternion spawnRotation;
        private readonly List<CollapsePiece> pieces = new List<CollapsePiece>();
        private int nextPiece;

        public float PathLength => path.Length;
        public float PlayerProgress { get; private set; }
        public float WaveProgress => wave.Position;
        public float WaveSpeed => wave.Speed;

        public float Gap => PlayerProgress - WaveProgress;
        public RunEnd End { get; private set; }
        public bool IsOver => End != RunEnd.None;

        private void Awake()
        {
            path = new TrackPath(GetWaypointPositions());
            controls = new RushControls();

            spawnPosition = player.transform.position;
            spawnRotation = player.transform.rotation;

            StartRun();
        }

        private void OnEnable() => controls.Player.Restart.Enable();
        private void OnDisable() => controls.Player.Restart.Disable();
        private void OnDestroy() => controls.Dispose();

        private void Update()
        {
            if (controls.Player.Restart.WasPressedThisFrame())
            {
                Restart();
                return;
            }

            if (IsOver)
                return;

            wave.Tick(Time.deltaTime);
            CollapsePiecesBehindWave();
            PlayerProgress = path.ProgressOf(player.transform.position);

            if (wave.HasCaught(PlayerProgress))
                EndRun(RunEnd.Caught);

            else if (player.transform.position.y < killHeight)
                EndRun(RunEnd.Fell);
        }

        private void StartRun()
        {
            wave = new CollapseWave(waveStartPosition, waveStartSpeed, waveAcceleration, waveMaxSpeed);
            PlayerProgress = path.ProgressOf(spawnPosition);
            End = RunEnd.None;
        }

        private void EndRun(RunEnd reason)
        {
            End = reason;
            player.Freeze();
            Debug.Log($"Run over: {reason}");
        }

        private void Restart()
        {
            foreach (CollapsePiece piece in pieces)
                piece.ResetPiece();
            nextPiece = 0;

            player.Respawn(spawnPosition, spawnRotation);
            StartRun();
        }

        private void CollapsePiecesBehindWave()
        {
            while (nextPiece < pieces.Count && pieces[nextPiece].Progress <= wave.Position)
            {
                pieces[nextPiece].Collapse();
                nextPiece++;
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

        private void Start()
        {
            pieces.AddRange(FindObjectsByType<CollapsePiece>(FindObjectsInactive.Include, FindObjectsSortMode.None));

            foreach (CollapsePiece piece in pieces)
                piece.Progress = path.ProgressOf(piece.transform.position);

            pieces.Sort((a, b) => a.Progress.CompareTo(b.Progress));
        }
    }
}
