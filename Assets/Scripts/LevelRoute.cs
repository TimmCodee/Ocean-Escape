using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OceanEscape
{
    [CreateAssetMenu(menuName = "Ocean Escape/Level Route")]
    public sealed class LevelRoute : ScriptableObject
    {
        public int number;
        public string gameplay, shop, arena;
        public Vector2 playerSpawn, bossSpawn;
        public AudioClip backgroundMusic, bossMusic;
        public Sprite foliage, waterfall;
        public Ending ending = new();

        [Serializable]
        public class Ending
        {
            public bool coastalDive;
            public Vector2 divingRock;
            [Tooltip("World coordinates for coastal dives, normalized viewport for the original cove.")]
            public Vector2 oceanEntry;
            [Min(1)] public float diveSeconds = 6, swimSeconds = 8;
            public Texture2D reef, kelp, splash;
            public string title;
        }

        static LevelRoute[] routes;
        static LevelRoute[] Routes => routes ??= Resources.LoadAll<LevelRoute>("Routes");

        public static LevelRoute ForScene(string scene)
        {
            foreach (var route in Routes)
                if (scene == route.gameplay || scene == route.shop || scene == route.arena)
                    return route;
            return null;
        }

        public static LevelRoute Current => ForScene(SceneManager.GetActiveScene().name);

        public static LevelRoute Find(int number)
        {
            foreach (var route in Routes)
                if (route.number == number) return route;
            throw new InvalidOperationException($"Missing route for level {number}");
        }
    }
}
