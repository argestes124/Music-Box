using UnityEngine;

namespace MusicBox
{
    [CreateAssetMenu(menuName = "Music Box/Chapter Theme")]
    public sealed class ChapterTheme : ScriptableObject
    {
        public string country;
        public Sprite title;
        public TextAsset palette;
        public MusicBank music;
        public Sprite[] landscape;
        public Sprite frame, gate, bell, leaf;
        public Sprite beam, key, portalA, portalB, stone, stoneAlt, padlock;
        public Sprite[] idleNotes, litNotes;
    }
}
