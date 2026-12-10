using System;
using System.Collections.Generic;
using TwoGirls.Data;
using UnityEngine;

namespace TwoGirls.Audio
{
    /// <summary>
    /// Sonidos provisorios hechos con matemática (ruido y ondas). Suenan "a prototipo",
    /// pero alcanzan para probar el ritmo de la noche. Se reemplazan desde el SoundBank.
    /// </summary>
    public static class PlaceholderSounds
    {
        const int Rate = 44100;
        static readonly Dictionary<SoundId, AudioClip> cache = new Dictionary<SoundId, AudioClip>();
        static readonly System.Random rng = new System.Random(7);

        public static AudioClip Get(SoundId id)
        {
            if (id == SoundId.None) return null;
            if (cache.TryGetValue(id, out var clip) && clip != null) return clip;
            clip = Generate(id);
            cache[id] = clip;
            return clip;
        }

        static AudioClip Generate(SoundId id)
        {
            switch (id)
            {
                case SoundId.Rain: return Make("Lluvia", 4f, Rain);
                case SoundId.Thunder: return Make("Trueno", 4.5f, Thunder);
                case SoundId.Footstep: return Make("Paso", 0.14f, Footstep);
                case SoundId.DoorOpen: return Make("PuertaAbre", 0.8f, t => Creak(t, 0.8f, 1f));
                case SoundId.DoorClose: return Make("PuertaCierra", 0.5f, t => Thud(t, 0.02f) + Creak(t, 0.5f, 0.3f));
                case SoundId.Knock: return Make("Golpe", 1f, Knock);
                case SoundId.Paper: return Make("Papel", 0.3f, Paper);
                case SoundId.ComputerBoot: return Make("Compu", 0.7f, Boot);
                case SoundId.Click: return Make("Click", 0.04f, t => Noise() * Env(t, 0f, 0.002f, 0.03f) * 0.6f);
                case SoundId.PhoneRing: return Make("Telefono", 2.2f, Ring);
                case SoundId.Scratch: return Make("Rasguño", 1.8f, Scratch);
                case SoundId.RoofSteps: return Make("Techo", 3.5f, Roof);
                case SoundId.PowerCut: return Make("Apagon", 1f, PowerCut);
                case SoundId.Sting: return Make("Tension", 3f, Sting);
                case SoundId.Message: return Make("Mensaje", 0.5f, t => Beep(t, 0f, 0.08f, 880f) + Beep(t, 0.14f, 0.1f, 1175f));
                default: return null;
            }
        }

        // ───────────── Sonidos ─────────────

        static float lp; // estado del filtro pasa-bajos

        static float Rain(float t)
        {
            float n = Noise();
            lp += (n - lp) * 0.25f;
            float drops = rng.NextDouble() < 0.0008 ? (float)(rng.NextDouble() * 0.6) : 0f;
            // Fundido en las puntas para que el loop no haga "clic".
            float edge = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((4f - t) / 0.05f);
            return (lp * 0.5f + drops) * edge * 0.6f;
        }

        static float brown;

        static float Thunder(float t)
        {
            brown = Mathf.Clamp(brown + Noise() * 0.04f, -1f, 1f) * 0.998f;
            float rumble = 0.6f + 0.4f * Mathf.Sin(t * 3.1f) * Mathf.Sin(t * 1.7f);
            return brown * rumble * Env(t, 0f, 0.15f, 4.3f) * 2.2f;
        }

        static float Footstep(float t)
        {
            lp += (Noise() - lp) * 0.15f;
            return (lp * 1.5f + Mathf.Sin(t * 2f * Mathf.PI * 90f) * 0.4f) * Env(t, 0f, 0.005f, 0.12f);
        }

        static float Creak(float t, float length, float amount)
        {
            float f = 180f + 120f * Mathf.Sin(t * 9f) + 60f * t;
            float saw = Mathf.Repeat(t * f, 1f) * 2f - 1f;
            float grain = Mathf.Abs(Mathf.Sin(t * 2f * Mathf.PI * 22f));
            return saw * grain * Env(t, 0f, 0.05f, length) * 0.25f * amount;
        }

        static float Thud(float t, float start)
        {
            float u = t - start;
            if (u < 0f) return 0f;
            return (Mathf.Sin(u * 2f * Mathf.PI * 70f) + Noise() * 0.3f) * Mathf.Exp(-u * 25f) * 0.9f;
        }

        static float Knock(float t) => Thud(t, 0.02f) + Thud(t, 0.3f) + Thud(t, 0.58f);

        static float Paper(float t)
        {
            float hp = Noise() - lp;
            lp += hp * 0.5f;
            float flutter = 0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI * 30f);
            return hp * flutter * Env(t, 0f, 0.02f, 0.28f) * 0.35f;
        }

        static float Boot(float t)
        {
            float f = 300f + 500f * t;
            return (Mathf.Sin(t * 2f * Mathf.PI * f) * 0.2f + Mathf.Sin(t * 2f * Mathf.PI * 60f) * 0.1f) * Env(t, 0f, 0.05f, 0.7f);
        }

        static float Ring(float t)
        {
            // Dos timbrazos de teléfono fijo.
            bool on = t < 0.9f || (t > 1.2f && t < 2.1f);
            if (!on) return 0f;
            float bell = Mathf.Sin(t * 2f * Mathf.PI * 440f) + Mathf.Sin(t * 2f * Mathf.PI * 480f);
            float trill = Mathf.Sign(Mathf.Sin(t * 2f * Mathf.PI * 20f)) * 0.5f + 0.5f;
            return bell * trill * 0.18f;
        }

        static float Scratch(float t)
        {
            float strokes = Mathf.Max(0f, Mathf.Sin(t * 2f * Mathf.PI * 1.6f));
            float hp = Noise() - lp;
            lp += hp * 0.3f;
            return hp * strokes * strokes * Env(t, 0f, 0.05f, 1.8f) * 0.7f;
        }

        static float Roof(float t)
        {
            // Pasos lentos sobre chapa: golpe grave + vibración metálica.
            float sum = 0f;
            for (int i = 0; i < 5; i++)
            {
                float start = 0.2f + i * 0.62f + (i % 2) * 0.07f;
                float u = t - start;
                if (u < 0f) continue;
                sum += (Mathf.Sin(u * 2f * Mathf.PI * 55f) * 0.8f + Mathf.Sin(u * 2f * Mathf.PI * 310f) * 0.2f) * Mathf.Exp(-u * 9f);
            }
            return sum * 0.7f;
        }

        static float PowerCut(float t)
        {
            float f = Mathf.Lerp(120f, 30f, t);
            return (Mathf.Sin(t * 2f * Mathf.PI * f) * 0.5f * Env(t, 0f, 0.01f, 0.9f)) + Thud(t, 0f) * 0.5f;
        }

        static float Sting(float t)
        {
            float a = Mathf.Sin(t * 2f * Mathf.PI * 110f) + Mathf.Sin(t * 2f * Mathf.PI * 116.5f) + Mathf.Sin(t * 2f * Mathf.PI * 155.6f) * 0.6f;
            float swell = Mathf.SmoothStep(0f, 1f, t / 1.8f) * Mathf.Clamp01((3f - t) / 0.6f);
            return a * swell * 0.15f;
        }

        static float Beep(float t, float start, float length, float freq)
        {
            float u = t - start;
            if (u < 0f || u > length) return 0f;
            return Mathf.Sin(u * 2f * Mathf.PI * freq) * 0.3f * Env(u, 0f, 0.005f, length);
        }

        // ───────────── Ayudas ─────────────

        static float Noise() => (float)(rng.NextDouble() * 2.0 - 1.0);

        /// <summary>Envolvente: sube en "attack" segundos y baja hasta cero en "end".</summary>
        static float Env(float t, float start, float attack, float end)
        {
            if (t < start || t > end) return 0f;
            float up = attack <= 0f ? 1f : Mathf.Clamp01((t - start) / attack);
            float down = Mathf.Clamp01((end - t) / Mathf.Max(0.0001f, end - start - attack));
            return up * down * down;
        }

        static AudioClip Make(string name, float seconds, Func<float, float> wave)
        {
            lp = 0f;
            brown = 0f;
            int samples = Mathf.CeilToInt(seconds * Rate);
            var data = new float[samples];
            for (int i = 0; i < samples; i++)
                data[i] = Mathf.Clamp(wave(i / (float)Rate), -1f, 1f);
            var clip = AudioClip.Create(name, samples, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
