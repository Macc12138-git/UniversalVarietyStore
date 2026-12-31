using UnityEngine;

namespace UniversalVarietyStore.Wasteland
{
    public sealed class MaliceCard : MonoBehaviour
    {
        [SerializeField] private CardJuiceAnimator juice = null;
        [SerializeField] private TextMesh label = null;
        [SerializeField] private TextMesh countdown = null;
        [SerializeField] private TextMesh strength = null;
        [SerializeField] private LineRenderer targetLockLine = null;

        internal void Reveal(int count)
        {
            WastelandHudController.BindFont(label);
            WastelandHudController.BindFont(countdown);
            WastelandHudController.BindFont(strength);
            strength.text = $"敌军 ×{count}";
            juice.HappyHop();
            ProceduralSfx.Play(Sfx.Ding);
        }

        internal void SetSeconds(int seconds) => countdown.text = $"尸潮侵袭 · {seconds}s";

        internal void LockOn(GridEntity site)
        {
            targetLockLine.SetPosition(0, transform.position);
            targetLockLine.SetPosition(1, site.transform.position);
            Color pulse = new Color(1, .13f, .11f, .62f + .26f * Mathf.Sin(Time.time * 6));
            targetLockLine.startColor = targetLockLine.endColor = pulse;
        }

        internal void Burst()
        {
            targetLockLine.enabled = false;
            GetComponent<CardBurst>().Burst();
        }
    }
}
