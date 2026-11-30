using UnityEngine;
using Rush.Core;
using TMPro;
using Rush.Race;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Rush.Presentation
{
    public class TitleMenu : MonoBehaviour
    {
        [Header("Main")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private Button playButton;
        [SerializeField] private Button levelsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private TMP_Text footer;

        [Header("Level select")]
        [SerializeField] private GameObject levelPanel;
        [SerializeField] private Button[] levelButtons;
        [SerializeField] private TMP_Text[] recordLabels;
        [SerializeField] private Button backButton;

        private CampaignProgress progress;

        private int LevelCount => LevelSequence.Levels.Length;

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            progress = CampaignStorage.Load();
            bool allDone = progress.AllCompleted(LevelCount);

            levelsButton.gameObject.SetActive(allDone);

            playButton.onClick.AddListener(() => LoadLevel(progress.NextLevel(LevelCount)));
            levelsButton.onClick.AddListener(() => ShowLevelSelect(true));
            backButton.onClick.AddListener(() => ShowLevelSelect(false));

            for(int i = 0; i < levelButtons.Length; i++)
            {
                int index = i;
                levelButtons[i].onClick.AddListener(() => LoadLevel(index));
            }

            if(quitButton != null)
            {
                quitButton.gameObject.SetActive(Application.platform != RuntimePlatform.WebGLPlayer);
                quitButton.onClick.AddListener(Application.Quit);
            }

            FillRecords();

            if(footer != null)
                footer.text = $"<b>Enter</b> confirm   <b>Esc</b> back   Levels cleared <b>{Mathf.Min(progress.levelsCompleted, LevelCount)}/{LevelCount}</b>";

            ShowLevelSelect(false);

        }

        private void Update()
        {
            if (levelPanel.activeSelf && UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                ShowLevelSelect(false);
        }

        private void FillRecords()
        {
            for(int i = 0; i < recordLabels.Length && i < LevelCount; i++)
            {
                RunRecord record = RecordStorage.Load(LevelSequence.Levels[i]);
                recordLabels[i].text = record.hasRecord ? $"BEST\n<size=150%>{record.bestTime:0.00} s</size>\nclosest call {record.bestMargin:0.0} m" : "BEST\n<size=150%>--.--</size>\nnot escaped yet";
            }
        }

        private void ShowLevelSelect(bool show)
        {
            mainPanel.SetActive(!show);
            levelPanel.SetActive(show);

            GameObject first = show && levelButtons.Length > 0 ? levelButtons[0].gameObject : playButton.gameObject;
            EventSystem.current?.SetSelectedGameObject(first);
        }

        private void LoadLevel(int index)
        {
            if (index < 0 || index >= LevelCount)
                return;

            string scene = LevelSequence.Levels[index];
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogWarning($"TitleMenu: scene '{scene}' is not in the Build Profiles scene list.");
                return;
            }

            SceneManager.LoadScene(scene);
        }
    }
}
