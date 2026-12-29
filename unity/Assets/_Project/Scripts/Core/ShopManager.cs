using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UniversalVarietyStore
{
    public enum ShopPhase { PreOpen, Open, ClosingSummary, StickerPick, DemoComplete }

    public readonly struct NightReview
    {
        public readonly string CustomerName, Quip;
        public readonly int Money;
        public readonly bool IsPerfect;

        public NightReview(string customerName, string quip, int money, bool isPerfect)
        {
            CustomerName = customerName;
            Quip = quip;
            Money = money;
            IsPerfect = isPerfect;
        }
    }

    public sealed class ShopManager : MonoBehaviour
    {
        public static ShopManager Instance { get; private set; }
        public Rect ShopBounds { get; } = new Rect(-6, -4, 12, 8);
        public int Money { get; private set; }
        public int ServedCount { get; private set; }
        public int DayIndex { get; private set; } = 1;
        public bool IsEndlessMode { get; private set; }
        public ShopPhase Phase { get; private set; }
        public bool IsModalPhase => Phase is ShopPhase.ClosingSummary or ShopPhase.StickerPick or ShopPhase.DemoComplete;
        public int WaveTarget => IsEndlessMode ? 7 : DayIndex + 3;
        public int NightMoney { get; private set; }
        public int WeirdStamps { get; private set; }
        public int NightStamps { get; private set; }
        public int NightServed => ServedCount;
        public int NightPerfectCount { get; private set; }
        public IReadOnlyList<NightReview> NightReviews { get; private set; }
        public IReadOnlyList<StickerDataSO> ActiveStickers { get; private set; }
        public IReadOnlyList<StickerDataSO> CurrentStickerChoices { get; private set; }
        public StickerModifiers Modifiers { get; private set; } = StickerModifiers.Default;
        public event System.Action<ShopPhase> OnPhaseChanged;
        public event System.Action OnStatsChanged;
        internal OpenSignStation OpenSign => openSign;
        internal bool IsClosing => closeAt >= 0;
        public bool IsBlackout { get; private set; }
        public PlayerController Player => player;
        public IReadOnlyList<CustomerAgent> Customers => guests;

        [SerializeField] private OpenSignStation openSign = null;
        [SerializeField] private MysteryBoxStation mysteryBoxPrefab = null;
        [SerializeField] private Transform[] blindBoxSpots = null;
        [SerializeField] private StickerDataSO[] stickerPool = null;
        [SerializeField] private ItemDataSO[] itemStockPool = null;
        [SerializeField] private ItemCard itemCardPrefab = null;
        [SerializeField] private PlayerController player = null;
        [SerializeField] private CustomerAgent customerPrefab = null;
        [SerializeField] private CustomerDataSO[] profiles = null;
        [SerializeField] private Transform entrance = null;
        [SerializeField] private Transform[] spots = null;
        [SerializeField] private SpriteRenderer dimmer = null, vignette = null;
        [SerializeField] private Transform[] rain = null;
        [SerializeField] private SpriteRenderer[] neon = null;
        private CustomerAgent[] guests;
        private int spawned;
        private float nextArrival;
        private float closeAt = -1;
        private readonly List<NightReview> reviews = new();
        private readonly List<StickerDataSO> active = new(), choices = new();
        private readonly List<MysteryBoxStation> boxes = new();

        private void Awake()
        {
            if (Instance && Instance != this) enabled = false;
            else Instance = this;
            NightReviews = reviews.AsReadOnly();
            ActiveStickers = active.AsReadOnly();
            CurrentStickerChoices = choices.AsReadOnly();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            guests = new CustomerAgent[spots.Length];
            RestartDemo();
        }

        private void SetPhase(ShopPhase phase)
        {
            Phase = phase;
            if (openSign) openSign.SetOpen(phase == ShopPhase.Open);
            if (IsModalPhase) player.StopControls();
            OnPhaseChanged?.Invoke(phase);
            OnStatsChanged?.Invoke();
        }

        public void RecordSale(int money, int stamps, bool perfect, string customerName, string line)
        {
            if (Phase != ShopPhase.Open || IsClosing) return;
            Money += money;
            NightMoney += money;
            WeirdStamps += stamps;
            NightStamps += stamps;
            ServedCount++;
            if (perfect) NightPerfectCount++;
            RecordReview(new NightReview(customerName, line, money, perfect));
        }

        private void RecordReview(NightReview review)
        {
            reviews.Add(review);
            OnStatsChanged?.Invoke();
        }

        public StickerModifiers GetModifiers()
        {
            var mods = StickerModifiers.Default;
            foreach (var sticker in active) sticker.ApplyTo(ref mods);
            return mods;
        }

        public void RestartDemo()
        {
            DayIndex = 1;
            IsEndlessMode = false;
            Money = WeirdStamps = 0;
            active.Clear();
            PrepareNight();
        }

        private void PrepareNight()
        {
            ClearGuests();
            player.ResetForNight();
            foreach (var card in FindObjectsByType<ItemCard>(FindObjectsSortMode.None))
            {
                if (card.gameObject.scene != gameObject.scene) continue;
                card.gameObject.SetActive(false);
                Destroy(card.gameObject);
            }
            foreach (var oven in FindObjectsByType<MicrowaveStation>(FindObjectsSortMode.None))
                if (oven.gameObject.scene == gameObject.scene) oven.ResetForNight();
            foreach (var table in FindObjectsByType<TapeTableStation>(FindObjectsSortMode.None))
                if (table.gameObject.scene == gameObject.scene) table.ResetForNight();
            foreach (var box in boxes)
            {
                if (!box) continue;
                box.gameObject.SetActive(false);
                Destroy(box.gameObject);
            }
            boxes.Clear();
            reviews.Clear();
            choices.Clear();
            NightMoney = NightStamps = ServedCount = NightPerfectCount = spawned = 0;
            closeAt = -1;
            IsBlackout = DayIndex == 3;
            Modifiers = GetModifiers();
            if (mysteryBoxPrefab && blindBoxSpots != null)
            {
                foreach (var spot in blindBoxSpots)
                {
                    if (boxes.Count >= 1 + Modifiers.ExtraBlindBoxCount) break;
                    if (!spot) continue;
                    var box = Instantiate(mysteryBoxPrefab, spot.position, Quaternion.identity, transform);
                    box.Initialize(itemCardPrefab, itemStockPool, ShopBounds);
                    boxes.Add(box);
                }
            }
            SetPhase(ShopPhase.PreOpen);
        }

        public void OpenShop()
        {
            if (Phase != ShopPhase.PreOpen) return;
            AdmitNext();
            SetPhase(ShopPhase.Open);
        }

        public void CloseShopEarly()
        {
            if (Phase != ShopPhase.Open || IsClosing) return;
            ClearGuests();
            ScheduleClosing();
        }

        private void ScheduleClosing()
        {
            closeAt = Time.time + .8f;
            if (openSign) openSign.SetOpen(false);
        }

        public void BeginStickerPick()
        {
            if (Phase != ShopPhase.ClosingSummary) return;
            if (DayIndex == 3 && !IsEndlessMode) SetPhase(ShopPhase.DemoComplete);
            else DrawChoices();
        }

        public void EnterEndlessMode()
        {
            if (Phase != ShopPhase.DemoComplete) return;
            IsEndlessMode = true;
            DrawChoices();
        }

        private void DrawChoices()
        {
            var seen = new HashSet<string>();
            foreach (var sticker in active) seen.Add(sticker.stickerId);
            foreach (var sticker in stickerPool)
                if (sticker && seen.Add(sticker.stickerId)) choices.Add(sticker);
            while (choices.Count > 3) choices.RemoveAt(Random.Range(0, choices.Count));
            if (choices.Count == 0) AdvanceNight();
            else SetPhase(ShopPhase.StickerPick);
        }

        public void SelectSticker(StickerDataSO sticker)
        {
            if (Phase != ShopPhase.StickerPick || !sticker || !choices.Contains(sticker)) return;
            active.Add(sticker);
            ProceduralSfx.Play(Sfx.Tape);
            StartNextNight();
        }

        public void StartNextNight()
        {
            if (Phase != ShopPhase.StickerPick || !choices.Exists(active.Contains)) return;
            AdvanceNight();
        }

        private void AdvanceNight()
        {
            DayIndex++;
            PrepareNight();
        }

        private void ClearGuests()
        {
            for (int index = 0; index < guests.Length; index++)
            {
                if (!guests[index]) continue;
                guests[index].gameObject.SetActive(false);
                Destroy(guests[index].gameObject);
                guests[index] = null;
            }
        }

        internal static bool IsWeird(CustomerDataSO profile) => profile.customerId is "ghost" or "blogger";

        private CustomerDataSO DrawProfile()
        {
            float Weight(CustomerDataSO profile) => IsWeird(profile) ? Modifiers.WeirdCustomerWeight : 1;
            float total = 0;
            foreach (var profile in profiles) total += Weight(profile);
            float roll = Random.value * total;
            foreach (var profile in profiles)
                if ((roll -= Weight(profile)) <= 0) return profile;
            return profiles[profiles.Length - 1];
        }

        private void AdmitNext()
        {
            for (int index = 0; index < guests.Length; index++)
            {
                if (guests[index]) continue;
                var profile = DrawProfile();
                var guest = Instantiate(customerPrefab, transform);
                guest.name = profile.displayName;
                guest.Initialize(profile, entrance.position, spots[index].position);
                guests[index] = guest;
                spawned++;
                nextArrival = Time.time + Random.Range(6f, 9f);
                return;
            }
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (!IsModalPhase && keyboard != null)
            {
                if (keyboard.tabKey.wasPressedThisFrame) IsBlackout = !IsBlackout;
                if (keyboard.rKey.wasPressedThisFrame)
                {
                    Money -= NightMoney;
                    WeirdStamps -= NightStamps;
                    PrepareNight();
                }
            }
            if (Phase == ShopPhase.Open)
            {
                if (IsClosing)
                {
                    if (Time.time >= closeAt) SetPhase(ShopPhase.ClosingSummary);
                }
                else if (spawned < WaveTarget)
                {
                    if (Time.time >= nextArrival) AdmitNext();
                }
                else if (!System.Array.Exists(guests, guest => guest != null)) ScheduleClosing();
            }
            AnimateWindow();
        }

        private void OnDrawGizmos()
        {
            Color previous = Gizmos.color;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(ShopBounds.center, ShopBounds.size);
            if (entrance) Gizmos.DrawWireCube(entrance.position, new Vector3(1.55f, 1.5f, 0));
            Gizmos.color = Color.yellow;
            if (spots != null)
                foreach (var spot in spots)
                    if (spot) Gizmos.DrawWireSphere(spot.position, .36f);
            Gizmos.color = previous;
        }

        public static Vector3 RainPosition(int index, float time)
        {
            float fall = Mathf.Repeat(time * (2 + index % 4 * .35f) + index * .37f, 1.12f);
            return new Vector3(-5.48f + index * .27f - .28f * fall, 3.9f - fall);
        }

        private void AnimateWindow()
        {
            dimmer.color = new Color(.025f, .015f, .1f, IsBlackout ? .83f : 0);
            vignette.color = new Color(.06f, .02f, .15f, IsBlackout ? .24f : .53f);
            for (int index = 0; index < rain.Length; index++)
                rain[index].localPosition = RainPosition(index, Time.time);
            foreach (var tube in neon)
            {
                float pulse = Mathf.Sin(Time.time * 5 + tube.transform.localPosition.x);
                tube.enabled = !IsBlackout && pulse > -.94f;
            }
        }
    }
}
