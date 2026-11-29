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
        [SerializeField] private Transform waypointsRoot;
        [SerializeField] private float killHeight = -10f;
        [SerializeField, Min(0)] private float finishDistance = 1f;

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
        private string levelId;

        public float PathLength => path.Length;
        public float PlayerProgress { get; private set; }
        public float WaveProgress => wave.Position;
        public float WaveSpeed => wave.Speed;

        public float Gap => PlayerProgress - WaveProgress;
        public RunEnd End { get; private set; }
        public bool IsOver => End != RunEnd.None;

        public float RunTime { get; private set; }
        public string LevelId => levelId;
        public float MinGap { get; private set; }
        public RunRecord Record { get; private set; }
        public bool NewBestTime { get; private set; }
        public event System.Action RunStarted;
        public event System.Action<RunEnd> RunEnded;

        private void Awake()
        {
            path = new TrackPath(GetWaypointPositions());
            controls = new RushControls();

            spawnPosition = player.transform.position;
            spawnRotation = player.transform.rotation;

            levelId = gameObject.scene.name;
            Record = RecordStorage.Load(levelId);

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

            RunTime += Time.deltaTime;
            MinGap = Mathf.Min(MinGap, Gap);

            if (PlayerProgress >= path.Length - finishDistance)
                EndRun(RunEnd.Finished);
            else if (wave.HasCaught(PlayerProgress))
                EndRun(RunEnd.Caught);

            else if (player.transform.position.y < killHeight)
                EndRun(RunEnd.Fell);
        }

        private void StartRun()
        {
            wave = new CollapseWave(waveStartPosition, waveStartSpeed, waveAcceleration, waveMaxSpeed);
            PlayerProgress = path.ProgressOf(spawnPosition);
            End = RunEnd.None;
            RunTime = 0f;
            MinGap = Gap;
            NewBestTime = false;
            RunStarted?.Invoke();
        }

        private void EndRun(RunEnd reason)
        {
            End = reason;
            player.Freeze();

            if (reason == RunEnd.Finished)
            {
                NewBestTime = Record.Submit(RunTime, MinGap);
                RecordStorage.Save(levelId, Record);
            }

            Debug.Log($"Run over: {reason} in {RunTime:0.00} s, closest call {MinGap:0.0} m");

            RunEnded?.Invoke(reason);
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
            Transform[] points = GetWaypoints();
            var positions = new Vector3[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                positions[i] = points[i].position;
            }

            return positions;
        }

        private void OnDrawGizmos()
        {
            Transform[] points = GetWaypoints();
            if (points == null || points.Length < 2)
                return;

            Gizmos.color = Color.cyan;
            for (int i = 0; i < points.Length - 1; i++)
            {
                if (points[i] != null && points[i + 1] != null)
                    Gizmos.DrawLine(points[i].position, points[i + 1].position);
            }

            Gizmos.color = Color.green;
            if (points[^1] != null)
                Gizmos.DrawWireSphere(points[^1].position + Vector3.up, 1.5f);

            if (Application.isPlaying && wave != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawSphere(path.PointAt(wave.Position) + Vector3.up, 1f);
            }
        }

        private void Start()
        {
            pieces.AddRange(FindObjectsByType<CollapsePiece>(FindObjectsInactive.Include));

            foreach (CollapsePiece piece in pieces)
                piece.Progress = path.ProgressOf(piece.transform.position);

            pieces.Sort((a, b) => a.Progress.CompareTo(b.Progress));
        }

        private Transform[] GetWaypoints()
        {
            if (waypointsRoot == null)
                return waypoints;

            var children = new Transform[waypointsRoot.childCount];

            for (int i = 0; i < children.Length; i++)
                children[i] = waypointsRoot.GetChild(i);

            return children;
        }
    }
}
