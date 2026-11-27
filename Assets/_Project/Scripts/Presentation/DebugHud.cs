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

        private float smoothedFps;
        private GUIStyle style;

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
                text = $"Wave gap   {run.Gap:0.0} m{(run.Caught ? "  <color=#ff8f8f>CAUGHT</color>" : "")}\n" +
                       $"Progress   {run.PlayerProgress:0} / {run.PathLength:0} m  (wave {run.WaveSpeed:0.0} m/s)\n" +
                       text;

            Vector2 size = style.CalcSize(new GUIContent(text));
            GUI.Box(new Rect(12, 12, size.x, size.y), text, style);

        }
    }
}
