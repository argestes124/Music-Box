using UnityEngine;

namespace MusicBox
{
    /// <summary>Local voice pool. Pausing or muting this level leaves other scene audio alone.</summary>
    [DisallowMultipleComponent]
    public sealed class MusicPlayer : MonoBehaviour
    {
        public MusicBank bank;
        [Range(0, 1)] public float volume = 0.84f;

        // Allow ringing tails over the next few steps while bounding rapid input.
        readonly AudioSource[] voices = new AudioSource[12];
        int nextVoice;
        bool muted;
        bool paused;

        void Awake()
        {
            for (int i = 0; i < voices.Length; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.loop = false;
                voices[i] = source;
            }
        }

        public void PlayStep(Vector2Int cell, bool replay, bool blocked)
        {
            if (!bank) return;
            Play(blocked ? bank.knock : bank.Note(bank.PitchIndex(cell), replay));
        }

        public void PlayPortal(Vector2Int cell, bool replay, bool entry)
        {
            // The two notes use separate voices so the entrance can ring through the exit.
            Play(bank.Note(bank.PitchIndex(cell), replay), entry ? .46f : 1f);
        }
        public void Fracture() => Play(bank.fracture);
        public void Pickup() => Play(bank.pickup);

        public void Audition(int degree)
        {
            if (bank && degree >= 0 && degree < bank.degreesPerOctave)
                Play(bank.Note(degree, false));
        }

        public void Win()
        {
            if (bank) Play(bank.ending);
        }

        void Play(AudioClip clip, float gain = 1f)
        {
            if (!clip || muted || paused || !isActiveAndEnabled) return;
            var voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            voice.Stop();
            voice.clip = clip;
            voice.volume = volume * gain;
            voice.Play();
        }

        public void SetMuted(bool value)
        {
            muted = value;
            if (muted) StopAll();
        }

        public void SetPaused(bool value)
        {
            if (paused == value) return;
            paused = value;
            foreach (var voice in voices)
            {
                if (!voice) continue;
                if (value) voice.Pause();
                else voice.UnPause();
            }
        }

        public void StopAll()
        {
            foreach (var voice in voices)
                if (voice) voice.Stop();
        }

        void OnDisable()
        {
            StopAll();
            paused = false;
        }
    }
}
