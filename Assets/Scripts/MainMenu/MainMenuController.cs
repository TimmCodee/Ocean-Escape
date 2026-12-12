using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OceanEscape
{
    public sealed class MainMenuController : MonoBehaviour
    {
        private const string VolumeKey = "OceanEscape.MasterVolume";
        private const string MuteKey = "OceanEscape.Muted";

        [SerializeField] private GameObject home;
        [SerializeField] private GameObject levels;
        [SerializeField] private GameObject settings;
        [SerializeField] private DifficultyMenu difficulty;
        [SerializeField] private Selectable playButton;
        [SerializeField] private Selectable levelsButton;
        [SerializeField] private Selectable settingsButton;
        [SerializeField] private Selectable firstLevel;
        [SerializeField] private Slider masterVolume;
        [SerializeField] private Toggle mute;
        [SerializeField] private Text volumeLabel;
        internal const string UnlockKey = "OceanEscape.PalmTrailUnlocked";
        [SerializeField] private Button palmTrail;
        private string nextScene;
        private bool openedFromLevels;

        private void Start()
        {
            ApplySavedAudioSettings();
            if (palmTrail != null)
            {
                palmTrail.interactable = PlayerPrefs.GetInt(UnlockKey) == 1;
                palmTrail.GetComponentInChildren<Text>(true).text = palmTrail.interactable
                    ? "Palm Trail" : "Palm Trail\nFinish Beach Run first";
            }
            if (masterVolume == null)
                return;

            masterVolume.SetValueWithoutNotify(PlayerPrefs.GetFloat(VolumeKey, 1f));
            mute.SetIsOnWithoutNotify(PlayerPrefs.GetInt(MuteKey) == 1);
            ApplyVolume();
            Select(playButton);
        }

        public void PlayPalmTrail() => OpenDifficulty(LevelRoute.Find(2).gameplay);

        public void Play() => OpenDifficulty(LevelRoute.Find(1).gameplay);

        public void OpenDifficulty(string sceneName)
        {
            nextScene = sceneName;
            openedFromLevels = levels.activeSelf;
            Show(difficulty.gameObject, null);
            Select(difficulty.Refresh());
        }

        public void BackFromDifficulty()
        {
            if (openedFromLevels)
                ShowLevels();
            else
                Show(home, playButton);
        }

        public void StartGame() => SceneManager.LoadScene(nextScene);
        public void ReturnToMenu() => SceneManager.LoadScene("MainMenu");

        public void ShowLevels() => Show(levels, firstLevel);
        public void ShowSettings() => Show(settings, masterVolume);
        public void BackFromLevels() => Show(home, levelsButton);
        public void BackFromSettings() => Show(home, settingsButton);

        public void ChangeVolume(float value)
        {
            PlayerPrefs.SetFloat(VolumeKey, value);
            ApplyVolume();
            PlayerPrefs.Save();
        }

        public void ChangeMute(bool value)
        {
            PlayerPrefs.SetInt(MuteKey, value ? 1 : 0);
            ApplyVolume();
            PlayerPrefs.Save();
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void ApplyVolume()
        {
            AudioListener.volume = mute.isOn ? 0f : masterVolume.value;
            volumeLabel.text = Mathf.RoundToInt(masterVolume.value * 100f) + "%";
        }

        internal static void ApplySavedAudioSettings()
        {
            AudioListener.volume = PlayerPrefs.GetInt(MuteKey) == 1
                ? 0f
                : Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
        }

        private void Show(GameObject panel, Selectable selection)
        {
            home.SetActive(panel == home);
            levels.SetActive(panel == levels);
            settings.SetActive(panel == settings);
            difficulty.gameObject.SetActive(panel == difficulty.gameObject);
            Select(selection);
        }

        private static void Select(Selectable selection)
        {
            if (EventSystem.current != null && selection != null)
                EventSystem.current.SetSelectedGameObject(selection.gameObject);
        }
    }
}
