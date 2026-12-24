using UnityEngine;

namespace MusicBox
{
    [CreateAssetMenu(menuName = "Music Box/Level")]
    public sealed class LevelDefinition : ScriptableObject
    {
        public ChapterTheme theme;
        [Min(1)] public int number = 1;
        public Vector2Int size = new Vector2Int(6, 6);
        public Vector2Int start = Vector2Int.one;
        public Vector2Int goal = new Vector2Int(3, 3);
        [Tooltip("One-based coordinates. Leave the key or both portal ends at (0,0) to disable them.")]
        public Vector2Int key, portalA, portalB;
        [Tooltip("Only the player's path can pick up the conductor cat. (0,0) disables it.")]
        public Vector2Int conductor;
        [Min(0)] public int cutLimit = 2;
        public Vector2Int[] stones = System.Array.Empty<Vector2Int>();
        [Tooltip("Next scene in build settings. Empty on the last level.")]
        public string nextScene;
        [Min(0.18f)] public float beatSeconds = .41f;
    }
}
