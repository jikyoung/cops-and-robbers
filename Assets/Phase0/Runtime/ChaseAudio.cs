using UnityEngine;

namespace CopsAndRobbers.Phase0
{
    // Short original synth cues and loops. No external audio is used.
    [RequireComponent(typeof(AudioSource))]
    public sealed class ChaseAudio : MonoBehaviour
    {
        private AudioSource _cue;
        private AudioSource _music;
        private AudioClip _found, _warning, _caught, _miss, _search, _released, _idleLoop, _searchLoop, _chaseLoop;
        private PoliceNpc _police;

        private void Awake()
        {
            _cue = GetComponent<AudioSource>();
            _music = gameObject.AddComponent<AudioSource>();
            _music.loop = true;
            _music.volume = 0.18f;
            _found = Make("Found", 0.075f, 440, 660, 880);
            _warning = Make("Grab warning", 0.055f, 740, 740, 980);
            _caught = Make("Caught", 0.115f, 430, 320, 190);
            _miss = Make("Miss", 0.09f, 520, 315, 185, 112);
            _search = Make("Lost sight", 0.09f, 523, 392, 523);
            _released = Make("Search ended", 0.12f, 392, 294, 262);
            _idleLoop = Make("Patrol loop", 0.3f, 131, 0, 196, 0, 165, 0, 196, 0);
            _searchLoop = Make("Search loop", 0.24f, 131, 0, 156, 131, 0, 146, 131, 0);
            _chaseLoop = Make("Chase loop", 0.17f, 131, 131, 156, 196, 131, 156, 233, 196);
        }

        public void Follow(PoliceNpc police)
        {
            _police = police;
            police.State.OnValueChanged += OnPoliceState;
            SetMusic(police.State.Value);
        }

        private void OnPoliceState(PoliceState previous, PoliceState current)
        {
            SetMusic(current);
            AudioClip clip = current switch
            {
                PoliceState.Chase when previous == PoliceState.Patrol => _found,
                PoliceState.Found => _found,
                PoliceState.Search or PoliceState.Investigate => _search,
                PoliceState.Released => _released,
                PoliceState.Windup => _warning,
                PoliceState.Caught => _caught,
                PoliceState.Miss => _miss,
                _ => null
            };
            if (clip != null) _cue.PlayOneShot(clip, 0.38f);
        }

        private void SetMusic(PoliceState state)
        {
            var clip = state switch
            {
                PoliceState.Waiting => null,
                PoliceState.Search or PoliceState.CutOff or PoliceState.Investigate => _searchLoop,
                PoliceState.Patrol or PoliceState.Released => _idleLoop,
                _ => _chaseLoop
            };
            if (_music.clip == clip) return;
            _music.Stop();
            _music.clip = clip;
            if (clip != null) _music.Play();
        }

        private static AudioClip Make(string name, float beat, params float[] notes)
        {
            const int rate = 22050;
            int length = Mathf.RoundToInt(rate * beat);
            var samples = new float[length * notes.Length];
            for (int note = 0; note < notes.Length; note++)
            {
                if (notes[note] == 0) continue;
                for (int i = 0; i < length; i++)
                {
                    float time = (float)i / rate;
                    float phase = 2 * Mathf.PI * notes[note] * time;
                    float envelope = Mathf.Clamp01(time / 0.012f) * (1 - (float)i / length);
                    samples[note * length + i] = (Mathf.Sin(phase) + 0.18f * Mathf.Sin(phase * 2)) * envelope * 0.5f;
                }
            }
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDestroy()
        {
            if (_police != null) _police.State.OnValueChanged -= OnPoliceState;
            foreach (var clip in new[] { _found, _warning, _caught, _miss, _search, _released, _idleLoop, _searchLoop, _chaseLoop }) Destroy(clip);
        }
    }
}
