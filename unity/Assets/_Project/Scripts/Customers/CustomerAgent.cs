using UnityEngine;

namespace UniversalVarietyStore
{
    public enum CustomerState { Entering, Waiting, Sleeping, Reacting, Leaving }

    public sealed class CustomerAgent : MonoBehaviour, IInteractable
    {
        public Transform Transform => transform;
        public CustomerDataSO Data { get; private set; }
        public CustomerState State { get; private set; }
        public ItemTag DemandTag { get; private set; }
        public string DemandText { get; private set; }
        public string BubbleText { get; private set; }
        public Color BubbleColor { get; private set; }
        public bool HasBubble => Time.time < bubbleUntil;

        private Vector2 entrance, spot;
        private float elapsed, bubbleUntil;
        [SerializeField] private CardJuiceAnimator juice = null;
        [SerializeField] private BoxCollider2D target = null;
        [SerializeField] private SpriteRenderer flash = null, body = null, glow = null, border = null;
        private HitstopManager effects;

        public void Initialize(CustomerDataSO profile, Vector2 door, Vector2 spot)
        {
            Data = profile;
            entrance = door;
            this.spot = spot;
            transform.position = door;
            DemandTag = profile.demandPool[Random.Range(0, profile.demandPool.Length)];
            DemandText = profile.wantsBurntOrCombined ? "糊了 / 拼装 / 双标签" : DemandTag.Label();
            Color tint = profile.cardColor;
            tint.a = profile.alpha;
            body.color = tint;
            border.color = new Color(1, 1, 1, profile.alpha);
            glow.enabled = profile.emitsGlow;
            glow.color = profile.cardColor;
            flash.enabled = profile.flashesCamera;
        }

        private void OnEnable()
        {
            effects = HitstopManager.Instance;
            if (effects) effects.SoundWave += Hear;
            ItemCard.ThrownHit += Hit;
        }

        private void OnDisable()
        {
            if (effects) effects.SoundWave -= Hear;
            ItemCard.ThrownHit -= Hit;
        }

        private void Update()
        {
            if (!Data) return;
            elapsed += Time.deltaTime;
            if (Data.flashesCamera) flash.enabled = Mathf.Repeat(Time.time, 2.7f) < .13f;
            if (Data.emitsGlow) juice.HeightZ = .12f + .1f * Mathf.Sin(Time.time * 3);
            switch (State)
            {
                case CustomerState.Entering:
                    if (Walk(spot)) WaitForOrder();
                    break;
                case CustomerState.Waiting:
                    if (Data.fallsAsleepAfterSeconds > 0 && elapsed >= Data.fallsAsleepAfterSeconds)
                    {
                        State = CustomerState.Sleeping;
                        juice.SpinDegrees = -18;
                    }
                    break;
                case CustomerState.Reacting:
                    if (elapsed >= 1.4f)
                    {
                        juice.SpinDegrees = 0;
                        State = CustomerState.Leaving;
                    }
                    break;
                case CustomerState.Leaving:
                    if (Walk(entrance)) Destroy(gameObject);
                    break;
            }
        }

        private bool Walk(Vector2 goal)
        {
            Vector2 current = transform.position;
            transform.position = Vector2.MoveTowards(current, goal, Data.moveSpeed * Time.deltaTime);
            bool arrived = (Vector2)transform.position == goal;
            juice.SetMovement(arrived ? 0 : 1, goal.x - current.x);
            return arrived;
        }

        private void WaitForOrder()
        {
            State = CustomerState.Waiting;
            elapsed = juice.SpinDegrees = 0;
        }

        private static string Pick(string[] lines) => lines is { Length: > 0 }
            ? lines[Random.Range(0, lines.Length)] : "……";

        private void Say(string line, Color color)
        {
            BubbleText = line;
            BubbleColor = color;
            bubbleUntil = Time.time + 1.4f;
        }

        private void Hear(Vector2 origin, float radius)
        {
            if (State == CustomerState.Sleeping && Vector2.Distance(origin, transform.position) <= Mathf.Min(3, radius))
                Wake();
        }

        private void Wake()
        {
            WaitForOrder();
            juice.Shake();
            Say(Pick(Data.wakeQuips), Color.yellow);
        }

        private bool Perfect(ItemCard card)
        {
            if (LovesTower(card.StackCount)) return true;
            if (!Data.wantsBurntOrCombined) return card.CurrentTags.HasAll(DemandTag);
            int bits = (int)(card.CurrentTags & (ItemTag.Hot | ItemTag.Cold | ItemTag.Bright |
                ItemTag.Loud | ItemTag.Sweet | ItemTag.Weird));
            return card.IsCombined || card.CurrentTags.HasAny(ItemTag.Burnt) || (bits & (bits - 1)) != 0;
        }

        private void Hit(ItemCard card, Collider2D other)
        {
            if (other != target || !target.enabled || !card.IsFlying) return;
            if (State != CustomerState.Sleeping && Perfect(card))
            {
                Sell(card, true, true);
                return;
            }
            card.BounceOff(card.transform.position - transform.position);
            ProceduralSfx.Play(Sfx.Impact);
            if (State == CustomerState.Sleeping)
            {
                Wake();
                return;
            }
            juice.Shake();
            ProceduralSfx.Play(Sfx.Grunt);
            string line = card.SourceItems[0].hitFaceQuip;
            Say(string.IsNullOrEmpty(line) ? Pick(Data.wrongQuips) : line, Color.yellow);
        }

        public void SetHighlighted(bool value) => juice.SetHighlighted(value && target.enabled);
        public void OnSecondaryInteract(PlayerController player) { }
        public bool CanInteract(IHoldableCard heldItem) => target.enabled && State != CustomerState.Sleeping && heldItem is ItemCard;
        public string GetPrompt(IHoldableCard heldItem) => !target.enabled ? "" :
            State == CustomerState.Sleeping ? "先用尖叫鸡或投掷叫醒！" :
            heldItem == null ? DemandText : $"[F] 递给{Data.displayName}";

        public void OnPrimaryInteract(PlayerController player)
        {
            if (!target.enabled || player.HeldItem is not ItemCard card) return;
            if (State == CustomerState.Sleeping)
            {
                Say("Zzz… 先叫醒我！", Color.cyan);
                return;
            }
            bool perfect = Perfect(card);
            if (!perfect && (Data.wantsBurntOrCombined || !card.CurrentTags.HasAny(DemandTag)))
            {
                juice.Shake();
                Say(Pick(card.StackCount >= 4 ? Data.giantTowerQuips : Data.wrongQuips), Color.yellow);
                return;
            }
            player.TakeHeldItem();
            Sell(card, perfect, false);
        }

        private bool LovesTower(int layers) => layers >= 4 && !Data.wantsBurntOrCombined &&
            ShopManager.Instance.Modifiers.GiantTowerMultiplier > 1;

        private void Sell(ItemCard card, bool perfect, bool airborne)
        {
            State = CustomerState.Reacting;
            elapsed = 0;
            target.enabled = false;
            SetHighlighted(false);
            juice.SetMovement(0, 0);
            var mods = ShopManager.Instance.Modifiers;
            int layers = card.StackCount;
            bool giant = layers >= 4;
            bool hot = card.CurrentTags.HasAny(ItemTag.Hot);
            bool lovesTower = LovesTower(layers);
            float revenue = card.BasePrice * Data.rewardMultiplier * (perfect ? 1 : .5f);
            if (ShopManager.IsWeird(Data)) revenue *= mods.WeirdCustomerMultiplier;
            revenue += (layers - 1) * mods.ExtraPricePerStackLayer;
            string line = Pick(giant && !lovesTower ? Data.giantTowerQuips : perfect ? Data.perfectQuips : Data.partialQuips);
            if (perfect)
            {
                if (Data.wantsBurntOrCombined && layers > 1)
                {
                    int tip = 2 * (layers - 1);
                    revenue = (revenue + tip) * (giant ? 2 : 1);
                    line = giant ? $"{layers}层！{line}赏双倍！" : $"{layers}层！{line}";
                }
                if (lovesTower) revenue *= mods.GiantTowerMultiplier;
                if (hot && layers >= 3) revenue *= mods.HotGiantTowerMultiplier;
                effects.Hitstop(.04f);
                ProceduralSfx.Play(Sfx.Coin);
                juice.HappyHop();
                ShopManager.Instance.Player.SetExpression(BagExpression.Happy, .9f);
            }
            else
            {
                ProceduralSfx.Play(Sfx.Grunt);
                juice.SpinDegrees = 14;
                juice.Shake();
            }
            if (hot) revenue *= mods.HotRevenueMultiplier;
            int money = Mathf.RoundToInt(revenue) + (airborne ? 5 : 0);
            if (card.CurrentTags.HasAny(ItemTag.Burnt)) money += mods.BurntTipBonus;
            int stamps = perfect ? 1 + mods.BonusStampsOnPerfect : 0;
            if (airborne || giant || card.HasSparked) stamps++;
            card.gameObject.SetActive(false);
            Destroy(card.gameObject);
            ShopManager.Instance.RecordSale(money, stamps, perfect, Data.displayName, line);
            Say(line, perfect ? Color.cyan : Color.yellow);
            effects.AddText(transform.position + Vector3.up * 1.45f,
                $"+{money}元" + (airborne ? "（含空投+5元）" : ""), Color.yellow);
        }
    }
}
