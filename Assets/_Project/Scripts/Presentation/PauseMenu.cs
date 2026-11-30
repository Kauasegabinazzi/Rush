using Rush.Race;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Rush.Presentation
{
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private CollapseRun run;
        [SerializeField] private GameObject panel;

        public bool IsPaused { get; private set; }

        private bool cursorWasLocked;

        private void OnEnable() => run.RunStarted += HandleRunStarted;
        private void OnDisable() => run.RunStarted -= HandleRunStarted;

        private void Start()
        {
            panel.SetActive(false);
            LockCursor(true);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            if (Application.platform == RuntimePlatform.WebGLPlayer && CheckBrowserUnlock())
                return;

            if (keyboard.escapeKey.wasPressedThisFrame && !run.IsOver)
                SetPaused(!IsPaused);

            if ((IsPaused || run.IsOver) && keyboard.qKey.wasPressedThisFrame)
                GoToTitle();
        }

        private void HandleRunStarted() => SetPaused(false);

        private bool CheckBrowserUnlock()
        {
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            bool releasedByBrowser = cursorWasLocked && !locked && !IsPaused && !run.IsOver;
            cursorWasLocked = locked;

            if (releasedByBrowser)
                SetPaused(true);

            return releasedByBrowser;
        }

        private void SetPaused(bool paused)
        {
            IsPaused = paused;
            panel.SetActive(paused);
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
            LockCursor(!paused);
        }

        private void GoToTitle()
        {
            SetPaused(false);
            if (Application.CanStreamedLevelBeLoaded(LevelSequence.TitleScene))
                SceneManager.LoadScene(LevelSequence.TitleScene);
        }

        private static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
