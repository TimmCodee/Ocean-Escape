using UnityEngine;
using UnityEngine.SceneManagement;

namespace OceanEscape
{
    public sealed class Soundtrack : MonoBehaviour
    {
        private const float FadeSeconds = 1.25f;
        private const float MusicGain = 0.65f;

        private static Soundtrack instance;
        private MusicCatalog catalog;
        private AudioSource foreground;
        private AudioSource background;
        private AudioClip requestedClip;
        private AudioClip levelClip;
        private bool hasScene;
        private int menuIndex;
        private int levelIndex;
        private int chaseIndex;
        private int extremeIndex;
        private int bossIndex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            MainMenuController.ApplySavedAudioSettings();
            var music = Resources.Load<MusicCatalog>("MusicCatalog");
            if (music == null)
                return;

            var player = new GameObject("Soundtrack");
            DontDestroyOnLoad(player);
            instance = player.AddComponent<Soundtrack>();
            instance.catalog = music;
            instance.foreground = instance.CreateSource();
            instance.background = instance.CreateSource();
            SceneManager.activeSceneChanged += instance.OnSceneChanged;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartInitialScene()
        {
            if (instance != null && !instance.hasScene)
                instance.OnSceneChanged(default, SceneManager.GetActiveScene());
        }

        private AudioSource CreateSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
            return source;
        }

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= OnSceneChanged;
            if (instance == this)
                instance = null;
        }

        private void OnSceneChanged(Scene previous, Scene current)
        {
            hasScene = true;
            var route = LevelRoute.ForScene(current.name);
            levelClip = route != null && current.name != route.arena ? route.backgroundMusic : null;
            if (route != null && current.name == route.gameplay && levelClip == null)
                levelClip = Next(catalog.level, ref levelIndex);
            if (current.name == "MainMenu")
                Request(Next(catalog.menu, ref menuIndex));
            else
                Request(levelClip);
        }

        internal static void BeginChase(bool extreme)
        {
            if (instance == null)
                return;

            var player = instance;
            var clip = extreme ? Next(player.catalog.extremeChase, ref player.extremeIndex) : null;
            clip = clip != null ? clip : Next(player.catalog.chase, ref player.chaseIndex);
            if (clip != null)
                player.Request(clip);
        }

        internal static void EndChase()
        {
            if (instance != null)
                instance.Request(instance.levelClip);
        }

        public static void BeginBossFight()
        {
            if (instance == null)
                return;

            var clip = LevelRoute.Current?.bossMusic;
            if (!clip) clip = Next(instance.catalog.boss, ref instance.bossIndex);
            if (clip != null)
                instance.Request(clip);
        }

        public static void EndBossFight() => EndChase();

        internal static void PlayEnding(AudioClip clip)
        {
            if (instance != null)
                instance.Request(clip);
        }

        private static AudioClip Next(AudioClip[] clips, ref int index)
        {
            if (clips == null || clips.Length == 0)
                return null;

            for (int attempt = 0; attempt < clips.Length; attempt++)
            {
                var clip = clips[index];
                index = (index + 1) % clips.Length;
                if (clip != null)
                    return clip;
            }

            return null;
        }

        private void Request(AudioClip clip) => requestedClip = clip;

        private void Update()
        {
            float step = MusicGain * Time.unscaledDeltaTime / FadeSeconds;
            if (requestedClip != null && foreground.clip != requestedClip)
            {
                if (background.clip == requestedClip)
                    (foreground, background) = (background, foreground);
                else if (background.clip == null)
                {
                    (foreground, background) = (background, foreground);
                    foreground.clip = requestedClip;
                    foreground.Play();
                }
            }

            Fade(foreground, foreground.clip == requestedClip ? MusicGain : 0f, step);
            Fade(background, 0f, step);
        }

        private static void Fade(AudioSource source, float target, float step)
        {
            if (source.clip == null)
                return;

            source.volume = Mathf.MoveTowards(source.volume, target, step);
            if (source.volume == 0f && target == 0f)
            {
                source.Stop();
                source.clip = null;
            }
        }
    }
}
