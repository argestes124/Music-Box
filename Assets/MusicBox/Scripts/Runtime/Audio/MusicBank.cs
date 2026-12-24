using UnityEngine;

namespace MusicBox
{
    /// <summary>One theme's playable pitches, ordered by scale position, starting at cell (1,1).</summary>
    [CreateAssetMenu(menuName = "Music Box/Music Bank")]
    public sealed class MusicBank : ScriptableObject
    {
        [Min(1)] public int degreesPerOctave = 5;
        [Min(1)] public int rowStride = 2;
        [Tooltip("The first octave is also used for the clickable note tags.")]
        public AudioClip[] playerNotes;
        public AudioClip[] replayNotes;
        public AudioClip knock;
        public AudioClip ending, fracture, pickup;

        public int PitchIndex(Vector2Int cell) => cell.x - 1 + (cell.y - 1) * rowStride;

        public int DegreeAt(Vector2Int cell) => PitchIndex(cell) % Mathf.Max(1, degreesPerOctave);

        public AudioClip Note(int index, bool replay)
        {
            var notes = replay ? replayNotes : playerNotes;
            if (index < 0 || notes == null || notes.Length == 0) return null;
            // Larger boards reuse the highest available octave of the same degree.
            if (index >= notes.Length)
            {
                int octave = Mathf.Max(1, degreesPerOctave);
                int degree = index % octave;
                if (degree >= notes.Length) return null;
                index = degree + (notes.Length - 1 - degree) / octave * octave;
            }
            return notes[index];
        }
    }
}
