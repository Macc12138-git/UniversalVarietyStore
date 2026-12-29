using UnityEngine;

namespace UniversalVarietyStore
{
    public sealed class OpenSignStation : MonoBehaviour, IInteractable
    {
        [SerializeField] private CardJuiceAnimator juice = null;
        [SerializeField] private SpriteRenderer board = null;
        public Transform Transform => transform;

        public void SetOpen(bool open) => board.color = open ? new Color(.12f, 1, .45f) : new Color(.52f, .07f, .12f);
        public bool CanInteract(IHoldableCard heldItem) => ShopManager.Instance &&
            !ShopManager.Instance.IsModalPhase && !ShopManager.Instance.IsClosing;
        public string GetPrompt(IHoldableCard heldItem) => !CanInteract(heldItem) ? string.Empty :
            ShopManager.Instance.Phase == ShopPhase.PreOpen ? "[F] 翻牌开店营业" : "[F] 提前打烊结算";
        public void SetHighlighted(bool highlighted) => juice.SetHighlighted(highlighted);
        public void OnSecondaryInteract(PlayerController player) { }

        public void OnPrimaryInteract(PlayerController player)
        {
            if (!CanInteract(player.HeldItem)) return;
            var shop = ShopManager.Instance;
            if (shop.Phase == ShopPhase.PreOpen) shop.OpenShop();
            else shop.CloseShopEarly();
            ProceduralSfx.Play(Sfx.Ding);
            juice.Squash();
        }
    }
}
