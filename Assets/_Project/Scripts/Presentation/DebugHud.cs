using UnityEngine;
using Rush.Movement;
using UnityEngine.InputSystem;

namespace Rush.Presentation
{
    public class DebugHud : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private bool visible = true;
        [SerializeField, Min(8)] private int fontSize = 18;
        [SerializeField] private Rush.Race.CollapseRun run;
        [SerializeField] private Rush.Race.LevelFlow flow;

        private float smoothedFps;
        private GUIStyle style;
        private GUIStyle messageStyle;


        private void Update()
        {
            if (Keyboard.current?.f1Key.wasPressedThisFrame == true)
                visible = !visible;

            float fpsNow = 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f);
            smoothedFps = Mathf.Lerp(smoothedFps, fpsNow, 0.1f);
        }

        private void OnGUI()
        {
            if (!visible || player == null)
                return;

            style ??= new GUIStyle(GUI.skin.box)
            {
                fontSize = fontSize,
                alignment = TextAnchor.UpperLeft,
                richText = true,
                padding = new RectOffset(12, 12, 10, 10)
            };

            string grounded = player.IsGrounded ? "<color=#6fdc96>YES</color>" : "<color=#ff8f8f>NO</color>";

            string text = $"State      {player.StateName}\n" +
                $"Landing    {player.LastLanding} ({player.LastImpactSpeed:0} m/s)\n" +
                $"Dash       {player.DashCharge * 100f:0}%{(player.DashCharge >= 1f ? "  READY" : "")}\n" +
                $"FPS        {smoothedFps:0}\n" +
                $"Speed      {player.Speed:0.0} m/s  ({player.Speed * 3.6f:0} km/h)\n" +
                $"Vertical   {player.VerticalSpeed:0.0} m/s\n" +
                $"Grounded   {grounded}\n" +
                $"Floor      {player.GroundAngle:0}°\n" +
                $"Position   {player.transform.position.x:0.0}, {player.transform.position.y:0.0}, {player.transform.position.z:0.0}\n" +
                "<size=12>F1 hides</size>";

            if (run != null)
                text = $"Time       {run.RunTime:0.00} s  (best {(run.Record.hasRecord ? $"{run.Record.bestTime:0.00} s" : "-")})\n" +
                       $"Wave gap   {run.Gap:0.0} m{(run.IsOver ? $"  <color=#ff8f8f>{run.End}</color>" : "")}\n" +
                       $"Progress   {run.PlayerProgress:0} / {run.PathLength:0} m  (wave {run.WaveSpeed:0.0} m/s)\n" +
                       text;

            Vector2 size = style.CalcSize(new GUIContent(text));
            GUI.Box(new Rect(12, 12, size.x, size.y), text, style);

            if (run != null && run.IsOver)
            {
                messageStyle ??= new GUIStyle(GUI.skin.label)
                {
                    fontSize = 40,
                    alignment = TextAnchor.MiddleCenter,
                    richText = true
                };

                string message = run.End switch
                {
                    Rush.Race.RunEnd.Caught => "Caught by the collapse!",
                    Rush.Race.RunEnd.Fell => "You fell!",
                    _ => $"Escaped! {run.RunTime:0.00} s" +
                         (run.NewBestTime ? "  <color=#ffd84a>NEW RECORD</color>" : "") +
                         $"\n<size=26>closest call: {run.MinGap:0.0} m</size>"
                };

                string hint = run.End == Rush.Race.RunEnd.Finished && flow != null && flow.CanContinue ? (flow.IsLastLevel ? "Space: back to the title   ·   R: try again" : "Space: next level   ·   R: try again") : "press R to restart";

                GUI.Label(new Rect(0, Screen.height * 0.35f, Screen.width, 160),
                    $"{message}\n<size=22>{hint}</size>", messageStyle);
            }

        }
    }
}
