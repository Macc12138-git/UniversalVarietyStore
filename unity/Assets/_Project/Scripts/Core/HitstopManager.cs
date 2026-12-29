using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace UniversalVarietyStore
{
    public sealed class HitstopManager : MonoBehaviour
    {
        public readonly struct FloatingText
        {
            public readonly Vector2 Origin;
            public readonly string Text;
            public readonly Color Color;
            private readonly float start, lifetime;
            public float Progress => Mathf.Clamp01((Time.time - start) / lifetime);
            public Vector2 WorldPosition => Origin + Vector2.up * Progress;

            public FloatingText(Vector2 origin, string text, Color color, float duration)
            {
                Origin = origin;
                Text = text;
                Color = color;
                start = Time.time;
                lifetime = Mathf.Max(.01f, duration);
            }
        }

        public static HitstopManager Instance { get; private set; }
        public event Action<Vector2, float> SoundWave;
        private readonly List<FloatingText> texts = new();
        public IReadOnlyList<FloatingText> FloatingTexts => texts;
        private readonly List<SpriteRenderer> rings = new();
        private float savedScale;
        private Camera shakenCamera;
        private Vector3 offset;
        private float shakeTime, shakeDuration, strength;

        [SerializeField] private WhiteboxArtSetSO artSet = null;

        private void OnEnable()
        {
            if (Instance && Instance != this) enabled = false;
            else
            {
                Instance = this;
                RuntimeSpriteFactory.Bind(artSet);
            }
        }

        private void OnDisable()
        {
            if (Instance != this) return;
            Instance = null;
            RuntimeSpriteFactory.Bind(null);
            StopAllCoroutines();
            RestoreTime();
            RemoveOffset();
            shakeTime = 0;
            foreach (var ring in rings) if (ring) Destroy(ring.gameObject);
            rings.Clear();
            texts.Clear();
        }

        public void Hitstop(float seconds = .04f)
        {
            if (isActiveAndEnabled && seconds > 0 && savedScale == 0 && Time.timeScale > 0)
                StartCoroutine(Freeze(seconds));
        }

        private IEnumerator Freeze(float seconds)
        {
            savedScale = Time.timeScale;
            Time.timeScale = 0;
            yield return new WaitForSecondsRealtime(seconds);
            RestoreTime();
        }

        private void RestoreTime()
        {
            if (savedScale > 0 && Time.timeScale == 0) Time.timeScale = savedScale;
            savedScale = 0;
        }

        public void Shake(float amplitude = .045f, float duration = .12f, Camera target = null)
        {
            RemoveOffset();
            shakenCamera = target ? target : Camera.main;
            strength = amplitude;
            shakeTime = shakeDuration = duration;
        }

        private void RemoveOffset()
        {
            if (shakenCamera && offset != Vector3.zero) shakenCamera.transform.position -= offset;
            offset = Vector3.zero;
        }

        public void AddText(Vector2 position, string text, Color color, float duration = .9f)
            => texts.Add(new FloatingText(position, text, color, duration));

        private void LateUpdate()
        {
            texts.RemoveAll(entry => entry.Progress >= 1);
            RemoveOffset();
            if (!shakenCamera || !shakenCamera.orthographic || shakeTime <= 0) return;
            float phase = Time.unscaledTime * 94;
            offset = new Vector3(Mathf.Sin(phase), Mathf.Cos(phase * 1.4f)) * (strength * shakeTime / shakeDuration);
            shakenCamera.transform.position += offset;
            shakeTime -= Time.unscaledDeltaTime;
        }

        // 声音立即广播一次，扩散仅作表现，不会每帧重复唤醒目标。
        public void EmitSoundWave(Vector2 origin, float radius = 3, Action<Collider2D> onHit = null, int mask = ~0)
        {
            if (!isActiveAndEnabled || radius <= 0) return;
            StartCoroutine(ExpandRing(origin, radius));
            SoundWave?.Invoke(origin, radius);
            if (onHit == null) return;
            foreach (var hit in Physics2D.OverlapCircleAll(origin, radius, mask)) onHit(hit);
        }

        private IEnumerator ExpandRing(Vector2 origin, float radius)
        {
            var ring = new GameObject("SoundRing").AddComponent<SpriteRenderer>();
            rings.Add(ring);
            ring.sprite = RuntimeSpriteFactory.SoundRing;
            ring.sortingOrder = 100;
            ring.transform.position = origin;
            for (float progress = 0; progress < 1 && ring; progress += Time.deltaTime / .42f)
            {
                ring.transform.localScale = Vector3.one * (2 * radius * progress);
                ring.color = new Color(1, .93f, .4f, 1 - progress);
                yield return null;
            }
            rings.Remove(ring);
            if (ring) Destroy(ring.gameObject);
        }
    }
}
