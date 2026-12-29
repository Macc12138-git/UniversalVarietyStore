using UnityEngine;

namespace UniversalVarietyStore
{
    public sealed class ShelfStation : MonoBehaviour, IInteractable
    {
        [SerializeField] private ItemDataSO stock = null;
        [SerializeField] private Rect bounds = new Rect(-6, -4, 12, 8);
        [SerializeField] private CardJuiceAnimator juice = null;
        [SerializeField] private SpriteRenderer sample = null;
        [SerializeField] private ItemCard itemCardPrefab = null;
        public Transform Transform => transform;
        public ItemDataSO Stock => stock;

        private void Awake() => ApplyStockVisual();

#if UNITY_EDITOR
        private void OnValidate()
        {
            UnityEditor.EditorApplication.delayCall -= Preview;
            UnityEditor.EditorApplication.delayCall += Preview;
        }

        private void Preview()
        {
            if (!this || !gameObject.scene.IsValid()) return;
            ApplyStockVisual();
            if (sample && UnityEditor.PrefabUtility.IsPartOfPrefabInstance(sample))
                UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(sample);
        }
#endif

        public void ApplyStockVisual()
        {
            if (sample) sample.color = stock ? stock.cardColor : Color.clear;
        }

        public bool CanInteract(IHoldableCard heldItem) => heldItem == null ? stock != null : heldItem is ItemCard;
        public string GetPrompt(IHoldableCard heldItem)
        {
            if (!CanInteract(heldItem)) return string.Empty;
            return heldItem == null ? $"[F] 拿取{stock.displayName}" : $"[F] 回收{heldItem.DisplayName}";
        }
        public void SetHighlighted(bool highlighted) => juice.SetHighlighted(highlighted);
        public void OnSecondaryInteract(PlayerController player) { }
        public void OnPrimaryInteract(PlayerController player)
        {
            if (!CanInteract(player.HeldItem)) return;
            if (player.HeldItem != null)
            {
                juice.Squash();
                Destroy(player.TakeHeldItem().Transform.gameObject);
                return;
            }
            if (!itemCardPrefab) return;
            juice.Squash();
            var card = ItemCard.Spawn(itemCardPrefab, stock, transform.position, bounds);
            if (!player.TryPickUp(card)) Destroy(card.gameObject);
        }
    }
}
