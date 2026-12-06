using System;
using UnityEngine;

namespace ProjectX.Core
{
    public enum Sfx { Conch, Drum, Hit, Swing, ArrowLoose, ArrowHit, Break, UiClick, Bell, Lotus, Roll, Horn }

    /// <summary>
    /// Placeholder sounds synthesised at start-up, so the prototype ships no audio files.
    /// Replace with recorded clips by assigning them in <see cref="AudioService"/>.
    /// </summary>
    public static class ProceduralAudio
    {
        public const int SampleRate = 22050;
        const float Tau = Mathf.PI * 2f;

        public static AudioClip Create(Sfx sfx)
        {
            float[] data;
            switch (sfx)
            {
                case Sfx.Conch: data = Conch(1.7f, 176f, 233f); break;
                case Sfx.Horn: data = Conch(1.1f, 98f, 82f); break;
                case Sfx.Drum: data = Drum(); break;
                case Sfx.Hit: data = Noise(0.14f, 0.35f, 160f, 11); break;
                case Sfx.Swing: data = Noise(0.2f, 0.12f, 0f, 12); break;
                case Sfx.Roll: data = Noise(0.3f, 0.06f, 0f, 13); break;
                case Sfx.ArrowLoose: data = Pluck(0.2f, 420f, 0.5f); break;
                case Sfx.ArrowHit: data = Noise(0.08f, 0.5f, 300f, 14); break;
                case Sfx.Break: data = Break(); break;
                case Sfx.UiClick: data = Pluck(0.06f, 880f, 0f); break;
                case Sfx.Bell: data = Bell(1.6f, 660f); break;
                default: data = Arpeggio(); break;
            }
            return ToClip(sfx.ToString(), data);
        }

        /// <summary>Seamless tanpura-like drone on Sa and Pa.</summary>
        public static AudioClip CreateDrone()
        {
            const float seconds = 8f;
            int count = (int)(SampleRate * seconds);
            var data = new float[count];
            // Frequencies are multiples of 1/8 Hz so the loop closes without a click.
            float[] notes = { 65.375f, 98f, 130.75f, 196.125f };
            float[] gains = { 0.5f, 0.3f, 0.35f, 0.16f };
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float sample = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float swell = 0.6f + 0.4f * Mathf.Sin(Tau * (0.125f * (n + 1)) * t + n);
                    for (int h = 1; h <= 4; h++)
                        sample += Mathf.Sin(Tau * notes[n] * h * t) * gains[n] * swell / (h * h);
                }
                data[i] = sample * 0.22f;
            }
            return ToClip("Drone", data);
        }

        static AudioClip ToClip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float[] Conch(float seconds, float fromHz, float toHz)
        {
            int count = (int)(SampleRate * seconds);
            var data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float glide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 4f));
                float hz = Mathf.Lerp(fromHz, toHz, glide) * (1f + 0.006f * Mathf.Sin(Tau * 5.5f * t * seconds));
                phase += Tau * hz / SampleRate;
                float envelope = Mathf.Clamp01(t * 10f) * Mathf.Clamp01((1f - t) * 3f);
                data[i] = (Mathf.Sin(phase) + 0.45f * Mathf.Sin(phase * 2f) + 0.22f * Mathf.Sin(phase * 3f)) * envelope * 0.4f;
            }
            return data;
        }

        static float[] Drum()
        {
            int count = (int)(SampleRate * 0.4f);
            var data = new float[count];
            var random = new System.Random(7);
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                phase += Tau * Mathf.Lerp(110f, 48f, t) / SampleRate;
                float body = Mathf.Sin(phase) * Mathf.Exp(-5f * t);
                float snap = ((float)random.NextDouble() * 2f - 1f) * Mathf.Exp(-40f * t) * 0.4f;
                data[i] = (body + snap) * 0.8f;
            }
            return data;
        }

        static float[] Noise(float seconds, float gain, float thumpHz, int seed)
        {
            int count = (int)(SampleRate * seconds);
            var data = new float[count];
            var random = new System.Random(seed);
            float smooth = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float white = (float)random.NextDouble() * 2f - 1f;
                // One-pole low pass. The cutoff sweeps down for a whoosh.
                float amount = Mathf.Lerp(0.6f, 0.08f, t);
                smooth += (white - smooth) * amount;
                float envelope = Mathf.Sin(Mathf.PI * Mathf.Sqrt(t));
                float thump = thumpHz > 0f ? Mathf.Sin(Tau * thumpHz * t * seconds) * Mathf.Exp(-12f * t) : 0f;
                data[i] = (smooth * envelope + thump) * gain * 2f;
            }
            return data;
        }

        static float[] Pluck(float seconds, float hz, float noise)
        {
            int count = (int)(SampleRate * seconds);
            var data = new float[count];
            var random = new System.Random(21);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float time = i / (float)SampleRate;
                float tone = Mathf.Sin(Tau * hz * time) + 0.4f * Mathf.Sin(Tau * hz * 2.01f * time);
                float hiss = ((float)random.NextDouble() * 2f - 1f) * noise * Mathf.Exp(-30f * t);
                data[i] = (tone * Mathf.Exp(-7f * t) + hiss) * 0.3f;
            }
            return data;
        }

        static float[] Break()
        {
            int count = (int)(SampleRate * 0.5f);
            var data = new float[count];
            var random = new System.Random(31);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float time = i / (float)SampleRate;
                float crack = ((float)random.NextDouble() * 2f - 1f) * Mathf.Exp(-9f * t);
                float fall = Mathf.Sin(Tau * Mathf.Lerp(520f, 90f, t) * time) * Mathf.Exp(-5f * t);
                data[i] = (crack * 0.6f + fall * 0.4f) * 0.6f;
            }
            return data;
        }

        static float[] Bell(float seconds, float hz)
        {
            int count = (int)(SampleRate * seconds);
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float time = i / (float)SampleRate;
                float sample = Mathf.Sin(Tau * hz * time) + 0.5f * Mathf.Sin(Tau * hz * 2.76f * time) +
                               0.25f * Mathf.Sin(Tau * hz * 5.4f * time);
                data[i] = sample * Mathf.Exp(-4f * t) * 0.22f;
            }
            return data;
        }

        static float[] Arpeggio()
        {
            float[] notes = { 392f, 523.25f, 659.25f, 784f };
            int per = (int)(SampleRate * 0.16f);
            int tail = (int)(SampleRate * 0.7f);
            var data = new float[per * notes.Length + tail];
            for (int n = 0; n < notes.Length; n++)
            {
                int start = n * per;
                for (int i = 0; i < per + tail && start + i < data.Length; i++)
                {
                    float time = i / (float)SampleRate;
                    data[start + i] += Mathf.Sin(Tau * notes[n] * time) * Mathf.Exp(-4.5f * time) * 0.16f;
                }
            }
            return data;
        }
    }
}
