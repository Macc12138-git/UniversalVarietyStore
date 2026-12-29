using UnityEngine;

namespace UniversalVarietyStore
{
    public sealed class TapeTableStation : MonoBehaviour, IInteractable, IHoldInteractable
    {
        [SerializeField] private CardJuiceAnimator juice = null;
        [SerializeField] private Transform visual = null;
        public Transform Transform => transform;
        public ItemCard SlotA { get; private set; }
        public ItemCard SlotB { get; private set; }
        public bool IsFull => SlotA && SlotB;
        public int SlotCount => (SlotA ? 1 : 0) + (SlotB ? 1 : 0);

        private const float WrapDuration = .65f;
        private float wrapTime;
        public float HoldProgress01 => Mathf.Clamp01(wrapTime / WrapDuration);
        public bool IsHoldInteracting => wrapTime > 0;
        public float WrapProgress01 => HoldProgress01;
        public bool IsWrapping => IsHoldInteracting;
        public bool CanHoldInteract(IHoldableCard heldItem) => IsFull;
        public bool CanInteract(IHoldableCard heldItem) => !IsFull && (heldItem == null ? SlotCount > 0 : heldItem is ItemCard);
        public string GetPrompt(IHoldableCard heldItem) => IsFull ? "[长按F] 缠胶带打包" :
            heldItem is ItemCard ? "[F] 放入打包台" : SlotCount > 0 ? "[F] 取回商品" : "打包台 0/2";
        public void SetHighlighted(bool highlighted) => juice.SetHighlighted(highlighted);
        public void OnSecondaryInteract(PlayerController player) { }

        public void OnPrimaryInteract(PlayerController player)
        {
            if (!CanInteract(player.HeldItem)) return;
            if (player.HeldItem != null) Insert((ItemCard)player.TakeHeldItem());
            else if (player.TryPickUp(SlotA ? SlotA : SlotB)) SlotA = SlotB = null;
        }

        public void CancelHoldInteract() => wrapTime = 0;
        internal void ResetForNight()
        {
            CancelHoldInteract();
            SlotA = SlotB = null;
        }
        private void OnDisable() => CancelHoldInteract();

        public bool TickHoldInteract(PlayerController player, float deltaTime)
        {
            if (!IsFull)
            {
                CancelHoldInteract();
                return false;
            }
            if (!IsHoldInteracting) ProceduralSfx.Play(Sfx.Tape);
            juice.Shake();
            wrapTime += deltaTime * (ShopManager.Instance?.Modifiers.TapeWrapSpeedMultiplier ?? 1);
            if (wrapTime < WrapDuration) return false;
            CancelHoldInteract();
            SlotA.Combine(SlotB);
            SlotB = null;
            juice.Squash();
            ProceduralSfx.Play(Sfx.Tape);
            HitstopManager.Instance?.Hitstop();
            if (player.HeldItem == null && player.TryPickUp(SlotA)) SlotA = null;
            return true;
        }

        public bool TryAcceptThrownItem(ItemCard card)
        {
            if (!isActiveAndEnabled || IsFull || !card || !card.IsFlying) return false;
            Insert(card);
            ProceduralSfx.Play(Sfx.Place);
            return true;
        }

        private void Insert(ItemCard card)
        {
            if (!SlotA) SlotA = card;
            else SlotB = card;
            card.Dock(visual, Vector2.right * (card == SlotA ? -.38f : .38f));
            juice.Squash();
        }
    }
}
