using System;
using UnityEngine;

namespace AxeThrowing
{
    /// <summary>Sound effects synthesised at start-up.</summary>
    public static class Sounds
    {
        const int Rate = 44100;

        public static AudioClip Thunk() => Make("Thunk", 0.35f, (t, noise) =>
            Mathf.Sin(2f * Mathf.PI * 95f * t) * Mathf.Exp(-t * 16f) * 0.8f +
            noise * Mathf.Exp(-t * 70f) * 0.6f);

        public static AudioClip Clank() => Make("Clank", 0.5f, (t, noise) =>
            (Mathf.Sin(2f * Mathf.PI * 1180f * t) + Mathf.Sin(2f * Mathf.PI * 1873f * t)) *
            Mathf.Exp(-t * 11f) * 0.25f + noise * Mathf.Exp(-t * 60f) * 0.4f);

        public static AudioClip Whoosh() => Make("Whoosh", 0.45f, (t, noise) =>
            noise * Mathf.Sin(Mathf.PI * t / 0.45f) * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 7f * t)) * 0.18f);

        public static AudioClip Cheer() => Make("Chime", 0.7f, (t, noise) =>
            Mathf.Sin(2f * Mathf.PI * (t < 0.12f ? 660f : t < 0.24f ? 880f : 1320f) * t) *
            Mathf.Exp(-t * 4f) * 0.3f);

        static AudioClip Make(string name, float seconds, Func<float, float, float> wave)
        {
            var random = new System.Random(name.Length);
            var data = new float[(int)(Rate * seconds)];
            float noise = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                noise = Mathf.Lerp(noise, (float)random.NextDouble() * 2f - 1f, 0.35f);
                data[i] = Mathf.Clamp(wave((float)i / Rate, noise), -1f, 1f);
            }
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
