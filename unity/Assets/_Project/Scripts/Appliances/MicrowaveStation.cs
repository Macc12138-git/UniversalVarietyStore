using UnityEngine;

namespace UniversalVarietyStore
{
    public enum MicrowaveStage { Empty, Heating, Hot, Burnt, ShortCircuit }

    public sealed class MicrowaveStation : MonoBehaviour, IInteractable
    {
        [SerializeField] private CardJuiceAnimator juice = null;
        [SerializeField] private Transform visual = null;
        private ItemCard item;
        private float elapsed;
        private float Speed => ShopManager.Instance?.Modifiers.MicrowaveSpeedMultiplier ?? 1;
        private float BurnThreshold => Speed > 1 ? 8 : 6;
        [SerializeField] private SpriteRenderer[] effects = null;

        public Transform Transform => transform;
        public bool HasItem => item != null;
        public bool IsRunning => HasItem && (Stage == MicrowaveStage.Heating || Stage == MicrowaveStage.Hot);
        public MicrowaveStage Stage { get; private set; }
        public float Progress01 => Stage switch
        {
            MicrowaveStage.Empty => 0,
            MicrowaveStage.Heating => Mathf.Clamp01(elapsed / (item.ExplodesInMicrowave ? 2 : 3)),
            MicrowaveStage.Hot => Mathf.Clamp01((elapsed - 3) / (BurnThreshold - 3)),
            _ => 1
        };
        public string StatusLabel => Stage switch
        {
            MicrowaveStage.Heating => "加热中",
            MicrowaveStage.Hot => "叮！快取出",
            MicrowaveStage.Burnt => "糊了！",
            MicrowaveStage.ShortCircuit => "短路！火花怪电池",
            _ => "空闲"
        };

        public bool CanInteract(IHoldableCard heldItem) => HasItem ? heldItem == null : heldItem is ItemCard;
        public string GetPrompt(IHoldableCard heldItem) => HasItem ?
            (heldItem == null ? $"[F] 取出{item.DisplayName}" : "微波炉已满") :
            heldItem == null ? "老式微波炉" : "[F] 放入微波炉";
        public void SetHighlighted(bool highlighted) => juice.SetHighlighted(highlighted);
        public void OnSecondaryInteract(PlayerController player) { }
        public void OnPrimaryInteract(PlayerController player)
        {
            if (!CanInteract(player.HeldItem)) return;
            if (!HasItem) Insert((ItemCard)player.TakeHeldItem());
            else if (player.TryPickUp(item)) ResetForNight();
        }

        internal void ResetForNight()
        {
            item = null;
            elapsed = 0;
            Stage = MicrowaveStage.Empty;
            foreach (var effect in effects) effect.enabled = false;
        }

        public bool TryAcceptThrownItem(ItemCard card)
        {
            if (!isActiveAndEnabled || HasItem || !card || !card.IsFlying) return false;
            Insert(card);
            ProceduralSfx.Play(Sfx.Place);
            return true;
        }

        private void Insert(ItemCard card)
        {
            item = card;
            item.Dock(visual, Vector2.left * .16f);
            elapsed = 0;
            Stage = MicrowaveStage.Heating;
            juice.Squash();
        }

        private void Update()
        {
            if (!HasItem || ShopManager.Instance?.IsModalPhase == true) return;
            elapsed += Time.deltaTime * Speed;
            if (Stage == MicrowaveStage.Heating && item.ExplodesInMicrowave && elapsed >= 2)
            {
                Stage = MicrowaveStage.ShortCircuit;
                item.Heat(true, true);
                ProceduralSfx.Play(Sfx.Spark);
                juice.Shake();
                HitstopManager.Instance?.Shake(.14f, .28f);
                HitstopManager.Instance?.Hitstop();
                HitstopManager.Instance?.AddText(transform.position, StatusLabel, Color.yellow);
            }
            if (Stage == MicrowaveStage.Heating && elapsed >= 3)
            {
                Stage = MicrowaveStage.Hot;
                item.Heat(false);
                ProceduralSfx.Play(Sfx.Ding);
                juice.Squash();
                HitstopManager.Instance?.AddText(transform.position, StatusLabel, Color.white);
            }
            if (Stage == MicrowaveStage.Hot && elapsed >= BurnThreshold)
            {
                Stage = MicrowaveStage.Burnt;
                item.Heat(true);
                HitstopManager.Instance?.AddText(transform.position, StatusLabel, Color.red);
            }
            if (!IsRunning) AnimateEffects();
        }

        private void AnimateEffects()
        {
            bool spark = Stage == MicrowaveStage.ShortCircuit;
            for (int index = 0; index < effects.Length; index++)
            {
                var effect = effects[index];
                effect.enabled = !spark || elapsed < 2.85f;
                float phase = Mathf.Repeat(elapsed * (spark ? 4 : .8f) + index * .37f, 1);
                if (spark)
                {
                    effect.color = Color.yellow;
                    effect.transform.localRotation = Quaternion.Euler(0, 0, index * 45);
                    effect.transform.localPosition = effect.transform.localRotation * Vector3.right * (.38f + phase * .6f);
                    effect.transform.localScale = new Vector3(.6f, .14f, 1);
                }
                else
                {
                    effect.color = new Color(.06f, .03f, .08f, 1 - phase);
                    effect.transform.localPosition = new Vector3(.24f * Mathf.Sin(index + phase * 5), .35f + phase);
                    effect.transform.localScale = Vector3.one * (.6f + phase);
                }
            }
        }
    }
}
