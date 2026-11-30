using Rush.Race;
using UnityEngine;

namespace Rush.Presentation
{
    public class RunAudio : MonoBehaviour
    {
        [SerializeField] private CollapseRun run;
        [SerializeField] private AudioSource stingers;
        [SerializeField] private AudioSource gooLoop;
        [SerializeField] private AudioSource music;

        [Header("Goo")]
        [SerializeField, Min(0f)] private float loudGap = 5f;
        [SerializeField, Min(0f)] private float silentGap = 45f;
        [SerializeField, Range(0f, 1f)] private float gooMaxVolume = 0.8f;

        [Header("Run end")]
        [SerializeField] private AudioClip caughtClip;
        [SerializeField] private AudioClip fellClip;
        [SerializeField] private AudioClip finishClip;
        [SerializeField] private AudioClip recordClip;
        [SerializeField, Range(0f, 1f)] private float duckedMusic = 0.25f;
        [SerializeField, Min(0.01f)] private float fadeSpeed = 1.5f;

        private float musicVolume;
        private float musicTarget;

        private void Awake()
        {
            musicVolume = music != null ? music.volume : 0f;
            musicTarget = musicVolume;
        }

        private void OnEnable()
        {
            run.RunStarted += HandleRunStarted;
            run.RunEnded += HandleRunEnded;
        }

        private void OnDisable()
        {
            run.RunStarted -= HandleRunStarted;
            run.RunEnded -= HandleRunEnded;
        }

        private void Update()
        {
            float closeness = 1f - Mathf.InverseLerp(loudGap, silentGap, run.Gap);
            float gooTarget = run.IsOver ? 0f : closeness * gooMaxVolume;
            gooLoop.volume = Mathf.MoveTowards(gooLoop.volume, gooTarget, fadeSpeed * Time.deltaTime);

            if (music != null)
                music.volume = Mathf.MoveTowards(music.volume, musicTarget, fadeSpeed * Time.deltaTime);
        }

        private void HandleRunStarted() => musicTarget = musicVolume;

        private void HandleRunEnded(RunEnd end)
        {
            musicTarget = musicVolume * duckedMusic;

            AudioClip clip = end switch
            {
                RunEnd.Caught => caughtClip,
                RunEnd.Fell => fellClip,
                RunEnd.Finished => run.NewBestTime && recordClip != null ? recordClip : finishClip,
                _ => null
            };

            if (clip != null)
                stingers.PlayOneShot(clip);
        }
    }
}