using UnityEngine;
using Rush.Core;
using Rush.Race;
using UnityEngine.Rendering;

namespace Rush.Replay
{
    public class GhostPlayer : MonoBehaviour
    {
        [SerializeField] private GhostRecorder recorder;
        [SerializeField] private CollapseRun run;
        [SerializeField] private Transform body;
        [SerializeField] private Material ghostMaterial;
        [SerializeField, Min(0)] private float crossFadeTime = 0.1f;

        private static readonly int SpeedParam = Animator.StringToHash("Speed");

        private Animator animator;
        private int currentAnimState;

        private void Awake()
        {
            animator = body.GetComponentInChildren<Animator>();
            ApplyGhostLook();
        }

        private void Update()
        {
            GhostRecording best = recorder.BestRecording;
            bool show = best != null;

            if (body.gameObject.activeSelf != show)
            {
                body.gameObject.SetActive(show);
                currentAnimState = 0;
            }

            if (!show)
                return;

            GhostSample s = GhostInterpolation.Evaluate(best, run.RunTime);

            body.SetPositionAndRotation(new Vector3(s.x, s.y, s.z), Quaternion.Euler(0f, s.yaw, 0f));
            animator.SetFloat(SpeedParam, s.animSpeed);

            if (s.animState != currentAnimState)
            {
                currentAnimState = s.animState;
                animator.CrossFadeInFixedTime(currentAnimState, crossFadeTime);
            }
        }

        private void ApplyGhostLook()
        {
            foreach(Renderer part in body.GetComponentsInChildren<Renderer>(true))
            {
                var materials = new Material[part.sharedMaterials.Length];
                for (int i = 0; i < materials.Length; i++)
                    materials[i] = ghostMaterial;

                part.sharedMaterials = materials;
                part.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }
}
