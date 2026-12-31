using UnityEngine;

namespace UniversalVarietyStore
{
    public sealed class CardJuiceAnimator : MonoBehaviour
    {
        [SerializeField] private Transform visualRoot;
        [SerializeField] private SpriteRenderer shadow;
        [SerializeField] private SpriteRenderer outline;
        private Vector3 restPosition, restScale, shadowScale;
        private Quaternion restRotation;
        private Color shadowColor;
        private float speed, phase, facing = 1, flip = 1, zoom = 1;
        private float squeeze, shake, hop;
        public float HeightZ { get; set; }
        public float SpinDegrees { get; set; }
        public bool UseUnscaledTime { get; set; }

        private void Awake()
        {
            if (visualRoot) Bind(visualRoot, shadow, outline);
        }

        // 只改视觉子节点，不移动碰撞体或脚底阴影。
        public void Bind(Transform visual, SpriteRenderer groundShadow = null, SpriteRenderer highlight = null)
        {
            visualRoot = visual;
            shadow = groundShadow;
            outline = highlight;
            restPosition = visual.localPosition;
            restScale = visual.localScale;
            restRotation = visual.localRotation;
            if (shadow)
            {
                shadowScale = shadow.transform.localScale;
                shadowColor = shadow.color;
            }
            SetHighlighted(false);
        }

        public void SetMovement(float normalizedSpeed, float horizontal)
        {
            speed = Mathf.Clamp01(normalizedSpeed);
            if (Mathf.Abs(horizontal) > .01f) facing = Mathf.Sign(horizontal);
        }

        private bool highlighted;
        public void SetHighlighted(bool value)
        {
            highlighted = value;
            if (outline) outline.enabled = value;
        }

        public void Squash() => squeeze = .12f;
        public void Shake() => shake = .18f;
        public void HappyHop() => hop = .48f;

        private void LateUpdate()
        {
            if (!visualRoot) return;
            float delta = UseUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            phase += delta * 13 * speed;
            float sway = Mathf.Sin(phase) * speed;
            flip = Mathf.MoveTowards(flip, facing, delta * 14);
            zoom = Mathf.MoveTowards(zoom, highlighted ? 1.08f : 1, delta);
            float squash = .19f * Mathf.Sin((1 - squeeze / .12f) * 2 * Mathf.PI);
            float jitter = Mathf.Sin(shake * 126) * shake / .18f;
            float lift = Mathf.Max(0, HeightZ) + .07f * Mathf.Abs(sway)
                + .32f * Mathf.Abs(Mathf.Sin(hop / .48f * 2 * Mathf.PI));
            visualRoot.localPosition = restPosition + new Vector3(jitter * .055f, lift);
            visualRoot.localRotation = restRotation * Quaternion.Euler(0, 0, SpinDegrees + sway * 6 + jitter * 5);
            visualRoot.localScale = Vector3.Scale(restScale,
                new Vector3(flip * zoom * (1 + squash), zoom * (1 - squash), 1));
            if (shadow)
            {
                float distance = Mathf.Clamp01(lift / 2);
                shadow.transform.localScale = shadowScale * (1 - distance * .35f);
                shadow.color = shadowColor * new Color(1, 1, 1, 1 - distance * .55f);
            }
            squeeze = Mathf.Max(0, squeeze - delta);
            shake = Mathf.Max(0, shake - delta);
            hop = Mathf.Max(0, hop - delta);
        }
    }
}
