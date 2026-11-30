using Rush.Movement;
using Rush.Race;
using TMPro;
using UnityEngine;

namespace Rush.Presentation
{
    public class ResultScreen : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private CollapseRun run;
        [SerializeField] private LevelFlow flow;
        [SerializeField] private string levelName = "LEVEL";
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text headerText;
        [SerializeField] private TMP_Text bigText;
        [SerializeField] private TMP_Text recordText;
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private TMP_Text hintText;
        [SerializeField, Min(0f)] private float finishDelay = 0.3f;
        [SerializeField, Min(0f)] private float failDelay = 0.8f;

        private bool hadRecord;
        private float previousBest;
        private float topSpeed;
        private int perfects;
        private int hards;
        private float showTimer;

        private void OnEnable()
        {
            player.Landed += HandleLanded;
            run.RunStarted += HandleRunStarted;
            run.RunEnded += HandleRunEnded;
        }

        private void OnDisable()
        {
            player.Landed -= HandleLanded;
            run.RunStarted -= HandleRunStarted;
            run.RunEnded -= HandleRunEnded;
        }

        private void Start() => HandleRunStarted();

        private void Update()
        {
            if (!run.IsOver)
            {
                topSpeed = Mathf.Max(topSpeed, player.Speed);
                return;
            }

            if (!panel.activeSelf)
            {
                showTimer -= Time.deltaTime;
                if (showTimer <= 0f)
                    panel.SetActive(true);
            }

            if (panel.activeSelf)
                hintText.text = Hint();
        }

        private void HandleRunStarted()
        {
            hadRecord = run.Record.hasRecord;
            previousBest = run.Record.bestTime;
            topSpeed = 0f;
            perfects = 0;
            hards = 0;
            panel.SetActive(false);
        }

        private void HandleLanded(LandingQuality quality)
        {
            if (quality == LandingQuality.Perfect)
                perfects++;
            else if (quality == LandingQuality.Hard)
                hards++;
        }

        private void HandleRunEnded(RunEnd end)
        {
            string progress = $"{RaceHud.FormatTime(run.RunTime)} survived  ·  {run.PlayerProgress:0} / {run.PathLength:0} m";

            switch (end)
            {
                case RunEnd.Finished:
                    headerText.text = $"{levelName}  ·  ESCAPED";
                    bigText.text = RaceHud.FormatTime(run.RunTime);
                    recordText.text = RecordLine();
                    break;
                case RunEnd.Caught:
                    headerText.text = $"{levelName}  ·  CAUGHT";
                    bigText.text = "<color=#D46BFF>THE GOO GOT YOU</color>";
                    recordText.text = progress;
                    break;
                default:
                    headerText.text = $"{levelName}  ·  FELL";
                    bigText.text = "<color=#FF5C6B>YOU FELL</color>";
                    recordText.text = progress;
                    break;
            }

            statsText.text =
                $"Closest call<pos=55%>{run.MinGap:0.0} m\n" +
                $"Top speed<pos=55%>{topSpeed:0} m/s\n" +
                $"Perfect landings<pos=55%>{perfects}\n" +
                $"Hard landings<pos=55%>{hards}";

            hintText.text = Hint();
            showTimer = end == RunEnd.Finished ? finishDelay : failDelay;
        }

        private string RecordLine()
        {
            if (!hadRecord)
                return "<color=#FF6A2B>FIRST ESCAPE!</color>";

            float difference = run.RunTime - previousBest;
            string sign = difference < 0f ? "-" : "+";
            string delta = $"{sign}{Mathf.Abs(difference):0.00}";

            return run.NewBestTime
                ? $"<color=#FF6A2B>NEW RECORD</color>  <color=#6FDC96>{delta}</color>"
                : $"<color=#7FB2FF>BEST {RaceHud.FormatTime(previousBest)}</color>  <color=#FF5C6B>{delta}</color>";
        }

        private string Hint()
        {
            string hint = Key("R", "TRY AGAIN");

            if (run.End == RunEnd.Finished && flow != null && flow.CanContinue)
                hint += "     " + Key("SPACE", flow.IsLastLevel ? "BACK TO TITLE" : "NEXT LEVEL");

            if (!(run.End == RunEnd.Finished && flow != null && flow.IsLastLevel))
                hint += "     " + Key("Q", "TITLE");

            return hint;
        }

        private static string Key(string key, string label) => $"<color=#FF6A2B>{key}</color> {label}";
    }
}
