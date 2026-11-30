using Rush.Movement;
using Rush.Race;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Rush.Presentation
{
    public class RaceHud : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private CollapseRun run;
        [SerializeField] private string levelName = "LEVEL";
        [SerializeField] private GameObject content;
        [SerializeField] private GameObject[] hideWhenOver;

        [Header("Time")]
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private TMP_Text bestText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private RectTransform progressFill;

        [Header("Speed")]
        [SerializeField] private TMP_Text speedText;
        [SerializeField] private RectTransform speedFill;
        [SerializeField, Min(1f)] private float speedBarMax = 40f;

        [Header("Dash")]
        [SerializeField] private TMP_Text dashLabel;
        [SerializeField] private RectTransform dashFill;
        [SerializeField] private Image dashImage;
        [SerializeField] private Color dashCharging = new Color(0.5f, 0.7f, 1f);
        [SerializeField] private Color dashReady = new Color(1f, 0.42f, 0.17f);

        [Header("Popup")]
        [SerializeField] private TMP_Text popupText;
        [SerializeField, Min(0.1f)] private float popupDuration = 0.9f;
        [SerializeField] private Color perfectColor = new Color(1f, 0.79f, 0.29f);
        [SerializeField] private Color hardColor = new Color(1f, 0.36f, 0.42f);

        private float popupTimer;
        private bool wasDashReady;

        private void OnEnable()
        {
            player.Landed += HandleLanded;
            run.RunStarted += HandleRunStarted;
        }

        private void OnDisable()
        {
            player.Landed -= HandleLanded;
            run.RunStarted -= HandleRunStarted;
        }

        private void Start()
        {
            levelText.text = levelName;
            HandleRunStarted();
        }

        private void Update()
        {
            bool over = run.IsOver;
            content.SetActive(!over);
            foreach (GameObject item in hideWhenOver)
            {
                if (item != null)
                    item.SetActive(!over);
            }

            if (over)
                return;

            timeText.text = FormatTime(run.RunTime);
            progressFill.localScale = new Vector3(Mathf.Clamp01(run.PlayerProgress / run.PathLength), 1f, 1f);

            speedText.text = $"{player.Speed:0}<size=50%> m/s</size>";
            speedFill.localScale = new Vector3(Mathf.Clamp01(player.Speed / speedBarMax), 1f, 1f);

            UpdateDash();
            UpdatePopup();
        }

        private void UpdateDash()
        {
            float charge = player.DashCharge;
            bool ready = charge >= 1f;

            dashFill.localScale = new Vector3(Mathf.Clamp01(charge), 1f, 1f);
            dashImage.color = ready ? dashReady : dashCharging;
            dashLabel.text = ready ? "<color=#FF6A2B>DASH READY</color>" : "DASH";

            if (ready && !wasDashReady)
                ShowPopup("DASH READY", dashCharging);
            wasDashReady = ready;
        }

        private void UpdatePopup()
        {
            if (popupTimer <= 0f)
            {
                popupText.alpha = 0f;
                return;
            }

            popupTimer -= Time.deltaTime;
            float t = Mathf.Clamp01(popupTimer / popupDuration);
            popupText.alpha = Mathf.Clamp01(t * 3f);
            popupText.rectTransform.localScale = Vector3.one * (1f + 0.3f * t * t * t * t);
        }

        private void HandleLanded(LandingQuality quality)
        {
            if (quality == LandingQuality.Perfect)
                ShowPopup("PERFECT!\n<size=45%>SPEED BOOST</size>", perfectColor);
            else if (quality == LandingQuality.Hard)
                ShowPopup("HARD LANDING\n<size=45%>SPEED LOST</size>", hardColor);
        }

        private void HandleRunStarted()
        {
            bestText.text = run.Record.hasRecord ? $"BEST {FormatTime(run.Record.bestTime)}" : "BEST -:--.--";
            popupTimer = 0f;
            popupText.alpha = 0f;
            wasDashReady = false;
        }

        private void ShowPopup(string message, Color color)
        {
            popupText.text = message;
            popupText.color = color;
            popupTimer = popupDuration;
        }

        public static string FormatTime(float seconds)
        {
            int minutes = Mathf.FloorToInt(seconds / 60f);
            return $"{minutes}:{seconds - minutes * 60f:00.00}";
        }
    }
}
