using UnityEngine;
using Rush.Movement;

namespace Rush.Presentation
{
    public class PlayerAudio : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private AudioSource sfx;
        [SerializeField] private AudioSource wind;

        [Header("Footsteps")]
        [SerializeField] private AudioClip[] footsteps;
        [SerializeField, Min(0.1f)] private float stepLength = 1.6f;
        [SerializeField, Range(0f, 1f)] private float footstepVolume = 0.4f;

        [Header("Moves")]
        [SerializeField] private AudioClip[] jumpClips;
        [SerializeField] private AudioClip[] dashClips;
        [SerializeField] private AudioClip[] landClips;
        [SerializeField] private AudioClip perfectClip;
        [SerializeField] private AudioClip hardClip;
        [SerializeField, Min(0f)] private float minLandImpact = 6f;

        [Header("Wind")]
        [SerializeField] private float windMinSpeed = 8f;
        [SerializeField] private float windMaxSpeed = 30f;
        [SerializeField, Range(0f, 1f)] private float windMaxVolume = 0.6f;
        [SerializeField, Min(0.01f)] private float windFade = 1.5f;

        private float stepDistance;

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

        private void Update()
        {
            UpdateFootsteps();
            UpdateWind();
        }

        private void UpdateFootsteps()
        {
            if (player.StateName != "Grounded" || player.Speed < 1f)
            {
                stepDistance = 0f;
                return;
            }

            stepDistance += player.Speed * Time.deltaTime;
            if(stepDistance >= stepLength)
            {
                stepDistance -= stepLength;
                PlayRandom(footsteps, footstepVolume);
            }
        }

        private void UpdateWind()
        {
            float t = Mathf.InverseLerp(windMinSpeed, windMaxSpeed, player.Speed);
            wind.volume = Mathf.MoveTowards(wind.volume, t * windMaxVolume, windFade * Time.deltaTime);
            wind.pitch = Mathf.Lerp(0.8f, 1.3f, t);
        }

        private void HandleStateChanged(string state)
        {
            if (state == "Air" && player.VerticalSpeed >= 6f)
                PlayRandom(jumpClips, 0.7f);
            else if (state == "Dash")
                PlayRandom(dashClips, 0.9f);
        }

        private void HandleLanded(LandingQuality quality)
        {
            switch (quality)
            {
                case LandingQuality.Perfect:
                    Play(perfectClip, 1f);
                    break;
                case LandingQuality.Hard:
                    Play(hardClip, 1f);
                    break;
                default:
                    if (player.LastImpactSpeed >= minLandImpact)
                    {
                        float volume = Mathf.Lerp(0.3f, 0.9f, Mathf.InverseLerp(minLandImpact, 30f, player.LastImpactSpeed));
                        PlayRandom(landClips, volume);
                    }
                    break;
            }
        }

        private void PlayRandom(AudioClip[] clips, float volume)
        {
            if (clips == null || clips.Length == 0)
                return;

            sfx.pitch = Random.Range(0.92f, 1.08f);
            sfx.PlayOneShot(clips[Random.Range(0, clips.Length)], volume);
        }

        private void Play(AudioClip clip, float volume)
        {
            if (clip == null)
                return;

            sfx.pitch = 1f;

            sfx.PlayOneShot(clip, volume);
        }

    }
}
