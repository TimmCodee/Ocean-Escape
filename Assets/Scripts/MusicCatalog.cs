using UnityEngine;

namespace OceanEscape
{
    public sealed class MusicCatalog : ScriptableObject
    {
        public AudioClip[] menu;
        public AudioClip[] level;
        public AudioClip[] chase;
        public AudioClip[] extremeChase;
        public AudioClip[] boss;
    }
}
