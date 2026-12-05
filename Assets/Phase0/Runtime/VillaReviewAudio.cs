#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using UnityEngine;

namespace CopsAndRobbers.Phase0
{
    // Captures the game's own listener mix for the opt-in villa playtest recording.
    public sealed class VillaReviewAudio : MonoBehaviour
    {
        private readonly object _gate = new();
        private float[] _samples;
        private int _count, _channels, _rate;
        private double _firstDsp, _clockOffset;

        public static VillaReviewAudio RecordListener(Camera camera, int seconds)
        {
            // A filter shares the first audio source on its object. Give the listener its own object.
            var microphone = new GameObject("Playtest recording listener");
            microphone.transform.SetParent(camera.transform, false);
            camera.GetComponent<AudioListener>().enabled = false;
            microphone.AddComponent<AudioListener>();
            var recording = microphone.AddComponent<VillaReviewAudio>();
            recording.Begin(seconds);
            return recording;
        }

        private void Begin(int seconds)
        {
            _rate = AudioSettings.outputSampleRate;
            _clockOffset = Time.realtimeSinceStartupAsDouble - AudioSettings.dspTime;
            lock (_gate) _samples = new float[_rate * 2 * seconds];
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            lock (_gate)
            {
                if (_samples == null) return;
                if (_count == 0)
                {
                    _firstDsp = AudioSettings.dspTime;
                    _channels = channels;
                }
                int length = Math.Min(data.Length, _samples.Length - _count);
                Array.Copy(data, 0, _samples, _count, length);
                _count += length;
            }
        }

        public void Finish(string path)
        {
            float[] captured;
            lock (_gate) { captured = _samples; _samples = null; }
            if (_count == 0 || _channels == 0) return;
            using var writer = new BinaryWriter(File.Create(path));
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + _count * 2);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)_channels);
            writer.Write(_rate);
            writer.Write(_rate * _channels * 2);
            writer.Write((short)(_channels * 2));
            writer.Write((short)16);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(_count * 2);
            for (int i = 0; i < _count; i++) writer.Write((short)(Mathf.Clamp(captured[i], -1, 1) * 32767));
            Debug.Log($"VILLA_AUDIO start={_firstDsp + _clockOffset:F3} samples={_count} channels={_channels} rate={_rate}");
        }
    }
}
#endif
