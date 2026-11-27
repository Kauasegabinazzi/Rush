using UnityEngine;
using Rush.Race;
using TMPro;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Rush.Presentation
{
    public class DangerHud : MonoBehaviour
    {
        [SerializeField] private CollapseRun run;

        [Header("Gap bar")]
        [SerializeField] private RectTransform barFill;
        [SerializeField] private Image barImage;
        [SerializeField] private TMP_Text gapText;
        [SerializeField, Min(1)] private float barMaxGap = 30f;
        [SerializeField] private Gradient barColor = new Gradient();

        [Header("Danger vignette")]
        [SerializeField] private Volume dangerVolume;
        [SerializeField, Min(0)] private float dangerStartGap = 10f;
        [SerializeField, Min(0)] private float dangerFullGap = 2f;
        [SerializeField, Min(0)] private float slowPulse = 1.5f;
        [SerializeField, Min(0)] private float fastPulse = 6f;

        private void Update()
        {
            float gap = run.End == RunEnd.Finished ? barMaxGap : Mathf.Max(0f, run.Gap);

            UpdateBar(gap);
            UpdateVignette(gap);
        }

        private void UpdateBar(float gap)
        {
            float fill = Mathf.Clamp01(gap / barMaxGap);

            barFill.localScale = new Vector3(fill, 1f, 1f);
            barImage.color = barColor.Evaluate(1f - fill);
            gapText.text = $"{gap:0} m";
        }

        private void UpdateVignette(float gap)
        {
            float danger = 1f - Mathf.InverseLerp(dangerFullGap, dangerStartGap, gap);

            if (run.End == RunEnd.Caught)
                danger = 1f;
            else if (run.End == RunEnd.Finished)
                danger = 0f;

            float pulsesPerSecond = Mathf.Lerp(slowPulse, fastPulse, danger);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * pulsesPerSecond * 2f * Mathf.PI);

            dangerVolume.weight = danger * Mathf.Lerp(0.5f, 1f, pulse);
        }
    }
}
