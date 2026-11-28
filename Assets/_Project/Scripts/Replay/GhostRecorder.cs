using UnityEngine;
using Rush.Core;
using Rush.Race;

namespace Rush.Replay
{
    public class GhostRecorder : MonoBehaviour
    {
        [SerializeField] private CollapseRun run;
        [SerializeField] private Transform target;
        [SerializeField] private Animator animator;
        [SerializeField, Range(10f, 120f)] private float samplesPerSecond = 50f;

        private static readonly int SpeedParam = Animator.StringToHash("Speed");

        private GhostRecording current;
        private float time;

        public bool IsRecording { get; private set; }
        public GhostRecording LastRecording { get; private set; }

        public GhostRecording BestRecording { get; private set; }

        private void Awake()
        {
            if (animator == null && target != null)
                animator = target.GetComponentInChildren<Animator>();
        }

        private void OnEnable()
        {
            run.RunStarted += Begin;
            run.RunEnded += HandleRunEnded;
        }

        private void OnDisable()
        {
            run.RunStarted -= Begin;
            run.RunEnded -= HandleRunEnded;
        }

        private void Start()
        {
            BestRecording = GhostStorage.Load(run.LevelId);
            Begin();
        }

        private void Update()
        {
            if (!IsRecording)
                return;

            time += Time.deltaTime;
            if (current.ShouldSample(time))
                TakeSample();
        }

        private void Begin()
        {
            current = new GhostRecording(1f / samplesPerSecond);
            time = 0f;
            IsRecording = true;
            TakeSample();
        }

        private void HandleRunEnded(RunEnd reason)
        {
            if (!IsRecording)
                return;

            TakeSample();
            IsRecording = false;
            LastRecording = current;

            if(reason == RunEnd.Finished && (run.NewBestTime || BestRecording == null))
            {
                BestRecording = current;
                GhostStorage.Save(run.LevelId, current);
                Debug.Log($"Ghost saved: {current.Count} samples");
            }

            Debug.Log($"Ghost recorded: {current.Count} samples, {current.Duration:0.00} s ({reason})");
        }

        private void TakeSample()
        {
            Vector3 position = target.position;

            current.Add(new GhostSample
            {
                time = time,
                x = position.x,
                y = position.y,
                z = position.z,
                yaw = target.eulerAngles.y,
                animState = animator.GetCurrentAnimatorStateInfo(0).shortNameHash,
                animSpeed = animator.GetFloat(SpeedParam)
            });
        }

        private void OnDrawGizmos()
        {
            if (LastRecording != null && LastRecording.Count >= 2)
            {
                Gizmos.color = Color.yellow;
                for (int i = 1; i < LastRecording.Count; i++)
                {
                    GhostSample a = LastRecording.samples[i - 1];
                    GhostSample b = LastRecording.samples[i];
                    Gizmos.DrawLine(new Vector3(a.x, a.y, a.z), new Vector3(b.x, b.y, b.z));
                }
            }
            if (Application.isPlaying && BestRecording != null)
            {
                GhostSample s = GhostInterpolation.Evaluate(BestRecording, run.RunTime);

                Gizmos.color = Color.magenta;
                Gizmos.DrawSphere(new Vector3(s.x, s.y + 1f, s.z), 0.5f);
            }
        }
    }
}
