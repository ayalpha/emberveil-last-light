using System;
using UnityEngine;

namespace Emberveil
{
    public sealed class RunicSoundscape : MonoBehaviour
    {
        private AudioSource[] voices;
        private AudioSource ambience;
        private AudioClip cast;
        private AudioClip impact;
        private AudioClip ward;
        private AudioClip wave;
        private AudioClip wind;
        private int voice;

        public void Initialize()
        {
            voices = new AudioSource[8];
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = new GameObject("Runic voice").AddComponent<AudioSource>();
                voices[i].transform.SetParent(transform, false);
                voices[i].spatialBlend = 1f;
                voices[i].rolloffMode = AudioRolloffMode.Linear;
                voices[i].minDistance = 1f;
                voices[i].maxDistance = 16f;
                voices[i].playOnAwake = false;
            }
            cast = Tone("Cast", 740f, 0.16f, 0.75f);
            impact = Tone("Impact", 190f, 0.2f, 0.25f);
            ward = Tone("Ward", 390f, 0.3f, 1.5f);
            wave = Tone("Wave", 220f, 0.85f, 1.75f);
            const int rate = 22050;
            float[] samples = new float[rate * 8];
            System.Random noise = new System.Random(419);
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)rate;
                float edge = Mathf.Min(1f, Mathf.Min(time, 8f - time) * 2f);
                samples[i] = edge * (Mathf.Sin(time * 2f * Mathf.PI * 55f) * 0.045f
                    + Mathf.Sin(time * 2f * Mathf.PI * 82.5f) * 0.025f + ((float)noise.NextDouble() - 0.5f) * 0.015f);
            }
            wind = AudioClip.Create("Grove wind", samples.Length, 1, rate, false);
            wind.SetData(samples, 0);
            ambience = gameObject.AddComponent<AudioSource>();
            ambience.clip = wind;
            ambience.loop = true;
            ambience.volume = 0.4f;
            ambience.spatialBlend = 0f;
            ambience.Play();
        }

        private AudioClip Tone(string label, float frequency, float duration, float sweep)
        {
            const int rate = 22050;
            float[] data = new float[(int)(rate * duration)];
            float phase = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)data.Length;
                phase += 2f * Mathf.PI * frequency * Mathf.Lerp(1f, sweep, t) / rate;
                float envelope = Mathf.Min(1f, t * 35f) * (1f - t) * (1f - t);
                data[i] = Mathf.Sin(phase) * envelope * 0.3f;
            }
            AudioClip clip = AudioClip.Create(label, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void Cast(Vector3 point) { Play(cast, point); }
        public void Impact(Vector3 point, bool blocked) { Play(blocked ? ward : impact, point); }
        public void Wave(Vector3 point) { Play(wave, point); }
        private void Play(AudioClip clip, Vector3 point)
        {
            AudioSource source = voices[voice++ % voices.Length];
            source.transform.position = point;
            source.PlayOneShot(clip, 0.7f);
        }
        public void SetPaused(bool value)
        {
            if (ambience == null) return;
            if (value) ambience.Pause(); else if (!ambience.isPlaying) ambience.UnPause();
            foreach (AudioSource source in voices) { if (value) source.Pause(); else source.UnPause(); }
        }
        private void OnDestroy()
        {
            if (cast != null) Destroy(cast);
            if (impact != null) Destroy(impact);
            if (ward != null) Destroy(ward);
            if (wave != null) Destroy(wave);
            if (wind != null) Destroy(wind);
        }
    }
}
