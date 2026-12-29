using UnityEngine;

namespace UniversalVarietyStore
{
    public sealed class MysteryBoxStation : MonoBehaviour, IInteractable
    {
        [SerializeField] private CardJuiceAnimator juice = null;
        [SerializeField] private ItemCard itemCardPrefab = null;
        [SerializeField] private ItemDataSO[] stockPool = null;
        [SerializeField] private Rect bounds = new(-6, -4, 12, 8);
        private bool opened;
        public Transform Transform => transform;

        internal void Initialize(ItemCard prefab, ItemDataSO[] stock, Rect area)
        {
            itemCardPrefab = prefab;
            stockPool = stock;
            bounds = area;
        }

        public bool CanInteract(IHoldableCard heldItem) => !opened && ShopManager.Instance && !ShopManager.Instance.IsModalPhase;
        public string GetPrompt(IHoldableCard heldItem) => CanInteract(heldItem) ? "[F] 拆神秘盲盒" : string.Empty;
        public void SetHighlighted(bool highlighted) => juice.SetHighlighted(highlighted);
        public void OnSecondaryInteract(PlayerController player) { }

        public void OnPrimaryInteract(PlayerController player)
        {
            if (!CanInteract(player.HeldItem)) return;
            Vector2 origin = transform.position;
            var card = ItemCard.SpawnMysteryReward(itemCardPrefab, stockPool, origin, bounds);
            if (!card) return;
            opened = true;
            juice.Squash();
            if (!player.TryPickUp(card)) card.DropBesideBox(origin);
            string prize = card.IsCombined ? "2层神秘胶带塔" : card.CurrentTags.HasAny(ItemTag.Weird) ? "双标签怪奇物" : "滚烫奇物";
            ProceduralSfx.Play(Sfx.Coin);
            HitstopManager.Instance?.Hitstop(.04f);
            HitstopManager.Instance?.AddText(origin + Vector2.up * .5f, $"盲盒开出：{prize}！", Color.yellow);
            Destroy(gameObject, .14f);
        }
    }
}
