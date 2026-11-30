using UnityEngine;
using Rush.Movement;
using UnityEngine.SceneManagement;
using Rush.Core;

namespace Rush.Race
{
    public class LevelFlow : MonoBehaviour
    {
        [SerializeField] private CollapseRun run;
        private RushControls controls;
        private int levelIndex;
        public bool CanContinue { get; private set; }
        public bool IsLastLevel => levelIndex == LevelSequence.Levels.Length - 1;

        private string NextScene => IsLastLevel || levelIndex < 0 ? LevelSequence.TitleScene : LevelSequence.Levels[levelIndex + 1];

        private void Awake()
        {
            controls = new RushControls();
            levelIndex = LevelSequence.IndexOf(gameObject.scene.name);
        }

        private void OnEnable()
        {
            controls.Player.Jump.Enable();
            run.RunStarted += HandleRunStarted;
            run.RunEnded += HandleRunEnded;
        }

        private void OnDisable()
        {
            controls.Player.Jump.Disable();
            run.RunStarted -= HandleRunStarted;
            run.RunEnded -= HandleRunEnded;
        }

        private void OnDestroy() => controls.Dispose();

        private void Update()
        {
            if (CanContinue && controls.Player.Jump.WasPressedThisFrame())
                LoadNext();
        }

        private void HandleRunStarted() => CanContinue = false;

        private void HandleRunEnded(RunEnd end)
        {
            if (end != RunEnd.Finished)
                return;

            if(levelIndex >= 0)
            {
                CampaignProgress progress = CampaignStorage.Load();
                if (progress.Complete(levelIndex))
                    CampaignStorage.Save(progress);
            }

            CanContinue = true;
        }

        private void LoadNext()
        {
            if (!Application.CanStreamedLevelBeLoaded(NextScene))
            {
                Debug.LogWarning($"LevelFlow: scene '{NextScene}' is not in the Build Profiles scene list.");
                return;
            }

            SceneManager.LoadScene(NextScene);
        }
    }
}
