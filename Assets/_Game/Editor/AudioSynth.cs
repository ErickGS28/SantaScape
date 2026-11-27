using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SantaEscape.EditorTools
{
    /// <summary>Sintetiza efectos y musica como WAV (sin archivos externos). Determinista: misma semilla, mismo audio.</summary>
    public static class AudioSynth
    {
        public const string Dir = "Assets/_Game/Audio";
        const int Rate = 44100;
        static System.Random rng;

        public static void WriteAll()
        {
            Directory.CreateDirectory(Dir);
            Save("sfx_coin", Coin());
            Save("sfx_gift", Gift());
            Save("sfx_jump", Jump());
            Save("sfx_slide", Slide());
            Save("sfx_land", Land());
            Save("sfx_lane", Lane());
            Save("sfx_hit", Hit());
            Save("sfx_caught", Caught());
            Save("sfx_whistle", Whistle());
            Save("sfx_step", Step());
            Save("sfx_escape", Escape());
            Save("sfx_click", Click());
            Save("music_run", Music());
            AssetDatabase.Refresh();

            var music = (AudioImporter)AssetImporter.GetAtPath(Dir + "/music_run.wav");
            if (music != null)
            {
                var s = music.defaultSampleSettings;
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
                music.defaultSampleSettings = s;
                music.SaveAndReimport();
            }
        }

        public static AudioClip Load(string name) { return AssetDatabase.LoadAssetAtPath<AudioClip>(Dir + "/" + name + ".wav"); }
        // ---------- Utilidades ----------

        static float Midi(float n) => 440f * Mathf.Pow(2f, (n - 69f) / 12f);
        static float[] NewBuf(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];
        static float Noise() => (float)(rng.NextDouble() * 2.0 - 1.0);

        static void Add(float[] buf, int index, float v, bool wrap)
        {
            if (wrap) index = ((index % buf.Length) + buf.Length) % buf.Length;
            else if (index < 0 || index >= buf.Length) return;
            buf[index] += v;
        }

        /// <summary>Campana: parciales inarmonicos con decaimiento exponencial (mas rapido en los agudos).</summary>
        static void Bell(float[] buf, float t0, float freq, float dur, float amp, bool wrap = false)
        {
            float[] ratio = { 1f, 2.0f, 2.76f, 5.4f };
            float[] gain = { 1f, 0.45f, 0.3f, 0.12f };
            float[] decay = { 3.0f, 4.5f, 6.5f, 11f };
            int start = Mathf.RoundToInt(t0 * Rate);
            int n = Mathf.RoundToInt(dur * Rate);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float attack = Mathf.Min(1f, t / 0.004f);
                float s = 0f;
                for (int p = 0; p < ratio.Length; p++)
                {
                    float f = freq * ratio[p];
                    if (f > 18000f) continue;
                    s += gain[p] * Mathf.Exp(-decay[p] * t) * Mathf.Sin(2f * Mathf.PI * f * t);
                }
                Add(buf, start + i, s * amp * attack, wrap);
            }
        }

        /// <summary>Tono suave con ataque/liberacion lineales. shape: 0 seno, 1 triangulo.</summary>
        static void Tone(float[] buf, float t0, float freq, float dur, float amp, float attack, float release, int shape = 0, bool wrap = false)
        {
            int start = Mathf.RoundToInt(t0 * Rate);
            int n = Mathf.RoundToInt(dur * Rate);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Min(1f, t / Mathf.Max(0.0001f, attack)) * Mathf.Min(1f, (dur - t) / Mathf.Max(0.0001f, release));
                float ph = freq * t;
                float w = shape == 0 ? Mathf.Sin(2f * Mathf.PI * ph) : (2f * Mathf.Abs(2f * (ph - Mathf.Floor(ph + 0.5f))) - 1f);
                Add(buf, start + i, w * env * amp, wrap);
            }
        }

        /// <summary>Barrido de seno de f0 a f1.</summary>
        static void Sweep(float[] buf, float t0, float f0, float f1, float dur, float amp, float decay)
        {
            int start = Mathf.RoundToInt(t0 * Rate);
            int n = Mathf.RoundToInt(dur * Rate);
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float k = t / dur;
                float f = Mathf.Lerp(f0, f1, k);
                phase += 2f * Mathf.PI * f / Rate;
                float env = Mathf.Exp(-decay * t) * Mathf.Min(1f, t / 0.005f);
                Add(buf, start + i, Mathf.Sin(phase) * env * amp, false);
            }
        }

        /// <summary>Ruido con filtro pasa-bajo de un polo (cutoff 0..1, mas alto = mas brillante).</summary>
        static void NoiseBurst(float[] buf, float t0, float dur, float amp, float decay, float cutoff, bool highpass = false, bool wrap = false)
        {
            int start = Mathf.RoundToInt(t0 * Rate);
            int n = Mathf.RoundToInt(dur * Rate);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float x = Noise();
                lp += (x - lp) * cutoff;
                float v = highpass ? x - lp : lp;
                float env = Mathf.Exp(-decay * t) * Mathf.Min(1f, t / 0.002f);
                Add(buf, start + i, v * env * amp, wrap);
            }
        }

        static void Normalize(float[] buf, float peak)
        {
            float m = 0f;
            for (int i = 0; i < buf.Length; i++) m = Mathf.Max(m, Mathf.Abs(buf[i]));
            if (m < 0.0001f) return;
            float g = peak / m;
            for (int i = 0; i < buf.Length; i++) buf[i] *= g;
        }

        static void Save(string name, float[] buf)
        {
            string path = Dir + "/" + name + ".wav";
            using (var fs = new FileStream(path, FileMode.Create))
            using (var w = new BinaryWriter(fs))
            {
                int dataLen = buf.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' });
                w.Write(36 + dataLen);
                w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                w.Write(16);
                w.Write((short)1);
                w.Write((short)1);
                w.Write(Rate);
                w.Write(Rate * 2);
                w.Write((short)2);
                w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' });
                w.Write(dataLen);
                for (int i = 0; i < buf.Length; i++)
                {
                    float v = Mathf.Clamp(buf[i], -1f, 1f);
                    w.Write((short)Mathf.RoundToInt(v * 32767f));
                }
            }
        }

        // ---------- Efectos ----------

        static float[] Coin()
        {
            rng = new System.Random(11);
            var b = NewBuf(0.55f);
            Bell(b, 0f, Midi(91), 0.5f, 0.5f);
            Bell(b, 0.065f, Midi(96), 0.5f, 0.42f);
            Normalize(b, 0.8f);
            return b;
        }

        static float[] Gift()
        {
            rng = new System.Random(12);
            var b = NewBuf(1.5f);
            float[] notes = { 72, 76, 79, 84, 88, 91 };
            for (int i = 0; i < notes.Length; i++) Bell(b, i * 0.07f, Midi(notes[i]), 1.0f, 0.4f);
            NoiseBurst(b, 0.3f, 0.5f, 0.05f, 6f, 0.9f, true);
            Normalize(b, 0.85f);
            return b;
        }

        static float[] Jump()
        {
            rng = new System.Random(13);
            var b = NewBuf(0.3f);
            Sweep(b, 0f, 230f, 560f, 0.24f, 0.45f, 9f);
            NoiseBurst(b, 0f, 0.22f, 0.25f, 12f, 0.3f, true);
            Normalize(b, 0.7f);
            return b;
        }

        static float[] Slide()
        {
            rng = new System.Random(14);
            var b = NewBuf(0.6f);
            NoiseBurst(b, 0f, 0.55f, 0.9f, 4.5f, 0.12f);
            NoiseBurst(b, 0f, 0.5f, 0.3f, 5f, 0.45f, true);
            Normalize(b, 0.65f);
            return b;
        }

        static float[] Land()
        {
            rng = new System.Random(15);
            var b = NewBuf(0.25f);
            Sweep(b, 0f, 130f, 48f, 0.2f, 0.8f, 14f);
            NoiseBurst(b, 0f, 0.12f, 0.5f, 28f, 0.2f);
            Normalize(b, 0.7f);
            return b;
        }

        static float[] Lane()
        {
            rng = new System.Random(16);
            var b = NewBuf(0.15f);
            NoiseBurst(b, 0f, 0.13f, 0.7f, 26f, 0.5f, true);
            Normalize(b, 0.5f);
            return b;
        }

        static float[] Hit()
        {
            rng = new System.Random(17);
            var b = NewBuf(0.7f);
            NoiseBurst(b, 0f, 0.5f, 0.9f, 9f, 0.22f);
            Sweep(b, 0f, 170f, 42f, 0.5f, 0.9f, 6f);
            Bell(b, 0.02f, Midi(46), 0.6f, 0.25f);
            Bell(b, 0.02f, Midi(52), 0.6f, 0.18f);
            Normalize(b, 0.95f);
            return b;
        }

        static float[] Caught()
        {
            rng = new System.Random(18);
            var b = NewBuf(2.2f);
            float[] notes = { 67, 64, 61, 55 };
            for (int i = 0; i < notes.Length; i++)
            {
                float t0 = i * 0.3f;
                int start = Mathf.RoundToInt(t0 * Rate);
                int n = Mathf.RoundToInt((i == 3 ? 1.0f : 0.32f) * Rate);
                float f = Midi(notes[i]);
                for (int k = 0; k < n; k++)
                {
                    float t = k / (float)Rate;
                    float vib = 1f + 0.015f * Mathf.Sin(2f * Mathf.PI * 7f * t);
                    float env = Mathf.Min(1f, t / 0.02f) * Mathf.Exp(-t * (i == 3 ? 2.2f : 5f));
                    float w = Mathf.Sin(2f * Mathf.PI * f * vib * t) + 0.4f * Mathf.Sin(4f * Mathf.PI * f * vib * t);
                    Add(b, start + k, w * env * 0.3f, false);
                }
            }
            NoiseBurst(b, 0f, 0.3f, 0.3f, 14f, 0.3f);
            Normalize(b, 0.85f);
            return b;
        }

        static float[] Whistle()
        {
            rng = new System.Random(19);
            var b = NewBuf(0.75f);
            float[] starts = { 0f, 0.28f };
            float[] durs = { 0.2f, 0.4f };
            for (int s = 0; s < 2; s++)
            {
                int i0 = Mathf.RoundToInt(starts[s] * Rate), n = Mathf.RoundToInt(durs[s] * Rate);
                float ph = 0f;
                for (int k = 0; k < n; k++)
                {
                    float t = k / (float)Rate;
                    float f = 2650f + 220f * Mathf.Sin(2f * Mathf.PI * 32f * t) + (s == 1 ? 180f * (t / durs[s]) : 0f);
                    ph += 2f * Mathf.PI * f / Rate;
                    float env = Mathf.Min(1f, t / 0.01f) * Mathf.Min(1f, (durs[s] - t) / 0.03f);
                    Add(b, i0 + k, (Mathf.Sin(ph) + 0.3f * Noise() * 0.2f) * env * 0.5f, false);
                }
            }
            Normalize(b, 0.55f);
            return b;
        }

        static float[] Step()
        {
            rng = new System.Random(20);
            var b = NewBuf(0.14f);
            NoiseBurst(b, 0f, 0.1f, 0.8f, 38f, 0.45f);
            NoiseBurst(b, 0.012f, 0.06f, 0.4f, 55f, 0.7f, true);
            Normalize(b, 0.5f);
            return b;
        }

        static float[] Escape()
        {
            rng = new System.Random(21);
            var b = NewBuf(2.4f);
            float[] notes = { 72, 76, 79, 84, 88, 91, 96 };
            for (int i = 0; i < notes.Length; i++) Bell(b, i * 0.1f, Midi(notes[i]), 1.4f, 0.4f);
            int[] chord = { 60, 64, 67, 72 };
            foreach (int n in chord) Tone(b, 0.5f, Midi(n), 1.6f, 0.12f, 0.05f, 1.0f, 1);
            NoiseBurst(b, 0.55f, 0.8f, 0.06f, 4f, 0.9f, true);
            Normalize(b, 0.9f);
            return b;
        }

        static float[] Click()
        {
            rng = new System.Random(22);
            var b = NewBuf(0.1f);
            Bell(b, 0f, Midi(84), 0.09f, 0.5f);
            Normalize(b, 0.5f);
            return b;
        }

        // ---------- Musica: "Jingle Bells" (dominio publico, 1857) arreglada con campanas y bajo ----------

        static float[] Music()
        {
            rng = new System.Random(30);
            const float bpm = 142f;
            float beat = 60f / bpm;
            float bar = beat * 4f;
            const int bars = 16;
            var b = NewBuf(bar * bars);

            // Melodia: (tiempo, nota, duracion en pulsos)
            float[][][] mel =
            {
                new[]{ new[]{0f,76f,1f}, new[]{1f,76f,1f}, new[]{2f,76f,2f} },
                new[]{ new[]{0f,76f,1f}, new[]{1f,76f,1f}, new[]{2f,76f,2f} },
                new[]{ new[]{0f,76f,1f}, new[]{1f,79f,1f}, new[]{2f,72f,1.5f}, new[]{3.5f,74f,0.5f} },
                new[]{ new[]{0f,76f,4f} },
                new[]{ new[]{0f,77f,1f}, new[]{1f,77f,1f}, new[]{2f,77f,1.5f}, new[]{3.5f,77f,0.5f} },
                new[]{ new[]{0f,77f,1f}, new[]{1f,76f,1f}, new[]{2f,76f,1f}, new[]{3f,76f,0.5f}, new[]{3.5f,76f,0.5f} },
                new[]{ new[]{0f,76f,1f}, new[]{1f,74f,1f}, new[]{2f,74f,1f}, new[]{3f,76f,1f} },
                new[]{ new[]{0f,74f,2f}, new[]{2f,79f,2f} },
            };
            float[][][] melEnd = { new[]{ new[]{0f,79f,1.5f}, new[]{1.5f,74f,0.5f}, new[]{2f,72f,2f} } };

            // Acordes por compas (raiz, tercera, quinta) en el registro medio.
            int[][] C = { new[]{48,52,55}, new[]{41,45,48}, new[]{43,47,50} };
            int[] chordOfBar = { 0, 0, 0, 0, 1, 1, 0, 2 };

            for (int k = 0; k < bars; k++)
            {
                float t0 = k * bar;
                int idx = k % 8;
                var notes = (k == bars - 1) ? melEnd[0] : mel[idx];
                int[] ch = C[(k == bars - 1) ? 0 : chordOfBar[idx]];

                foreach (var m in notes)
                {
                    float t = t0 + m[0] * beat;
                    Bell(b, t, Midi(m[1]), Mathf.Max(0.5f, m[2] * beat + 0.4f), 0.2f, true);
                    Tone(b, t, Midi(m[1] - 12), Mathf.Min(m[2] * beat, 0.5f), 0.045f, 0.005f, 0.12f, 1, true);
                }

                // Bajo: raiz en los tiempos 1 y 3 (oom), acorde en 2 y 4 (pah).
                for (int s = 0; s < 4; s++)
                {
                    float t = t0 + s * beat;
                    if (s % 2 == 0)
                    {
                        Tone(b, t, Midi(ch[0] - 12), beat * 0.8f, 0.2f, 0.006f, 0.22f, 1, true);
                        Sweep(b, t, 120f, 48f, 0.12f, 0.22f, 22f);
                    }
                    else
                    {
                        foreach (int n in ch) Tone(b, t, Midi(n + 12), beat * 0.35f, 0.05f, 0.004f, 0.12f, 1, true);
                    }
                }

                // Cascabeles de trineo en corcheas, con acento en los tiempos.
                for (int s = 0; s < 8; s++)
                {
                    float amp = (s % 2 == 0) ? 0.05f : 0.032f;
                    NoiseBurst(b, t0 + s * beat * 0.5f, 0.05f, amp, 70f, 0.4f, true, true);
                    Bell(b, t0 + s * beat * 0.5f, 3200f, 0.12f, 0.012f, true);
                }
            }
            Normalize(b, 0.8f);
            return b;
        }
    }
}
