using System.Collections.Generic;
using UnityEngine;

namespace UniversalVarietyStore
{
    public enum Sfx { Pickup, Place, Throw, Bounce, Ding, Spark, Tape, Chicken, Coin, Impact, Grunt }

    public static class ProceduralSfx
    {
        private const int SampleRate = 44100;
        private static readonly Dictionary<Sfx, AudioClip> clips = new();
        private static AudioSource source;

        public static void Play(Sfx sound, float volume = 1)
        {
            if (!source)
            {
                source = new GameObject("ProceduralSfx").AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0;
            }
            source.PlayOneShot(GetClip(sound), Mathf.Clamp01(volume));
        }

        public static AudioClip GetClip(Sfx sound)
        {
            if (clips.TryGetValue(sound, out AudioClip clip) && clip) return clip;
            // 时长、起止频率、摩擦噪声占比。局部随机数不影响游戏随机序列。
            (float duration, float start, float end, float noise) = sound switch
            {
                Sfx.Pickup => (.11f, 360, 940, .06f),
                Sfx.Place => (.1f, 390, 130, .16f),
                Sfx.Throw => (.2f, 540, 160, .94f),
                Sfx.Bounce => (.14f, 245, 590, .04f),
                Sfx.Ding => (.65f, 1040, 1040, 0f),
                Sfx.Spark => (.22f, 670, 120, .76f),
                Sfx.Tape => (.32f, 165, 380, .9f),
                Sfx.Chicken => (.45f, 810, 330, .1f),
                Sfx.Coin => (.27f, 880, 1320, 0f),
                Sfx.Impact => (.19f, 190, 62, .26f),
                _ => (.28f, 180, 105, .06f)
            };
            var samples = new float[(int)(duration * SampleRate)];
            var random = new System.Random((int)sound);
            float phase = 0, filtered = 0;
            for (int index = 0; index < samples.Length; index++)
            {
                float time = (float)index / SampleRate;
                float progress = time / duration;
                float frequency = Mathf.Lerp(start, end, progress);
                float envelope = Mathf.Clamp01(time * 300) * (1 - progress);
                switch (sound)
                {
                    case Sfx.Coin: frequency = time < .075f ? start : end; break;
                    case Sfx.Ding: envelope *= Mathf.Exp(-4 * progress); break;
                    case Sfx.Chicken: frequency += 90 * Mathf.Sin(80 * time); break;
                    case Sfx.Grunt: frequency += 40 * Mathf.Sin(19 * time); break;
                    case Sfx.Throw: envelope *= Mathf.Sin(Mathf.PI * progress) * 2; break;
                    case Sfx.Spark: envelope *= Mathf.Max(0, Mathf.Sin(137 * time)); break;
                    case Sfx.Tape: envelope *= .65f + .35f * Mathf.Sin(phase); break;
                }
                phase += 2 * Mathf.PI * frequency / SampleRate;
                filtered += ((float)random.NextDouble() * 2 - 1 - filtered) * .24f;
                float tone = Mathf.Sin(phase) + .28f * Mathf.Sin(phase * (sound == Sfx.Ding ? 2.71f : 2));
                samples[index] = .15f * envelope * Mathf.Lerp(tone, filtered * 2, noise);
            }
            clip = AudioClip.Create(sound.ToString(), samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clips[sound] = clip;
        }
    }
}
