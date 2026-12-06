using UnityEngine;

namespace Prismbloom
{
    /// <summary>
    /// Tiny procedural synth. Every sound is generated from sine/square math at runtime,
    /// so the project ships no audio files.
    /// </summary>
    public sealed class SynthAudio : MonoBehaviour
    {
        private const int SampleRate = 44100;
        private const string MuteKey = "Prismbloom.sound";

        private AudioSource _source;
        private AudioClip _click;
        private AudioClip _rotate;
        private AudioClip _win;
        private AudioClip _error;

        public bool Muted { get; private set; }

        public void Init()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.volume = 0.55f;
            Muted = PlayerPrefs.GetInt(MuteKey, 1) == 0;

            _click = BuildTone("click", new[] { 1180f }, 0.045f, 0.35f, false);
            _rotate = BuildSweep("rotate", 420f, 760f, 0.085f, 0.4f);
            _win = BuildTone("win", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.11f, 0.35f, false);
            _error = BuildTone("error", new[] { 150f }, 0.13f, 0.3f, true);
        }

        public void PlayClick() { Play(_click); }
        public void PlayRotate() { Play(_rotate); }
        public void PlayWin() { Play(_win); }
        public void PlayError() { Play(_error); }

        public void ToggleMute()
        {
            Muted = !Muted;
            PlayerPrefs.SetInt(MuteKey, Muted ? 0 : 1);
            PlayerPrefs.Save();
        }

        private void Play(AudioClip clip)
        {
            if (Muted || clip == null || _source == null) return;
            _source.PlayOneShot(clip);
        }

        private static AudioClip BuildTone(string name, float[] frequencies, float noteDuration, float gain, bool square)
        {
            var total = Mathf.CeilToInt(SampleRate * noteDuration * frequencies.Length);
            var data = new float[total];
            var perNote = Mathf.CeilToInt(SampleRate * noteDuration);
            for (var n = 0; n < frequencies.Length; n++)
            {
                var f = frequencies[n];
                for (var i = 0; i < perNote && n * perNote + i < total; i++)
                {
                    var t = i / (float)SampleRate;
                    var env = Mathf.Exp(-t * 9f) * Mathf.Min(1f, i / 200f);
                    var phase = 2f * Mathf.PI * f * t;
                    var s = square ? Mathf.Sign(Mathf.Sin(phase)) * 0.5f : Mathf.Sin(phase) + 0.25f * Mathf.Sin(phase * 2f);
                    data[n * perNote + i] = s * env * gain;
                }
            }
            var clip = AudioClip.Create(name, total, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildSweep(string name, float from, float to, float duration, float gain)
        {
            var total = Mathf.CeilToInt(SampleRate * duration);
            var data = new float[total];
            var phase = 0f;
            for (var i = 0; i < total; i++)
            {
                var t = i / (float)total;
                var f = Mathf.Lerp(from, to, t);
                phase += 2f * Mathf.PI * f / SampleRate;
                var env = Mathf.Sin(t * Mathf.PI);
                data[i] = Mathf.Sin(phase) * env * gain;
            }
            var clip = AudioClip.Create(name, total, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
