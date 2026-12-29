using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UniversalVarietyStore
{
    [DefaultExecutionOrder(50)]
    [RequireComponent(typeof(Canvas))]
    public sealed class M2ShopHudController : MonoBehaviour
    {
        [System.Serializable]
        public struct StickerCard
        {
            public Button card, confirm;
            public Image stripe;
            public Text archetype, title, rule, quip;
        }

        [SerializeField] private ShopManager shop = null;
        [SerializeField] private WhiteboxOverlayUI whiteboxOverlay = null;
        [SerializeField] private Text[] allTexts = null;

        [Header("营业状态")]
        [SerializeField] private GameObject topBar = null;
        [SerializeField] private Text dayPhaseText = null, moneyText = null, stampsText = null, servedText = null;
        [SerializeField] private Text weatherText = null, controlsText = null, stickerCountText = null;
        [SerializeField] private Image[] stickerBadgeRoots = null;
        [SerializeField] private Text[] badgeLabels = null;

        [Header("打烊手账")]
        [SerializeField] private GameObject closingModal = null;
        [SerializeField] private Text closingTitleText = null, closingStatsText = null, closingNextLabel = null;
        [SerializeField] private GameObject[] reviewCards = null;
        [SerializeField] private Text[] reviewLabels = null;
        [SerializeField] private Button closingNextButton = null;

        [Header("店规贴纸")]
        [SerializeField] private GameObject stickerPickModal = null;
        [SerializeField] private StickerCard[] stickerCards = null;

        [Header("通关总结")]
        [SerializeField] private GameObject demoCompleteModal = null;
        [SerializeField] private Text summaryText = null;
        [SerializeField] private Button endlessButton = null, restartButton = null;

        private Font font;
        private UnityAction[] pickActions;
        private bool blackout, closing;

        private void Awake()
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "PingFang SC", "Hiragino Sans GB", "Noto Sans CJK SC", "SimHei", "Arial" }, 28);
            foreach (var label in allTexts) label.font = font;
            if (!shop)
            {
                enabled = false;
                return;
            }
            closingNextButton.onClick.AddListener(shop.BeginStickerPick);
            endlessButton.onClick.AddListener(shop.EnterEndlessMode);
            restartButton.onClick.AddListener(shop.RestartDemo);
            pickActions = new UnityAction[stickerCards.Length];
            for (int index = 0; index < stickerCards.Length; index++)
            {
                int slot = index;
                pickActions[index] = () => shop.SelectSticker(shop.CurrentStickerChoices[slot]);
                stickerCards[index].card.onClick.AddListener(pickActions[index]);
                stickerCards[index].confirm.onClick.AddListener(pickActions[index]);
            }
        }

        private void OnDestroy()
        {
            if (font) Destroy(font);
            if (pickActions == null) return;
            if (closingNextButton) closingNextButton.onClick.RemoveListener(shop.BeginStickerPick);
            if (endlessButton) endlessButton.onClick.RemoveListener(shop.EnterEndlessMode);
            if (restartButton) restartButton.onClick.RemoveListener(shop.RestartDemo);
            for (int index = 0; index < stickerCards.Length; index++)
            {
                var slot = stickerCards[index];
                if (slot.card) slot.card.onClick.RemoveListener(pickActions[index]);
                if (slot.confirm) slot.confirm.onClick.RemoveListener(pickActions[index]);
            }
        }

        private void OnEnable()
        {
            if (whiteboxOverlay) whiteboxOverlay.SuppressModalAndTopHud = true;
            shop.OnPhaseChanged += ShowPhase;
            shop.OnStatsChanged += RefreshStats;
            ShowPhase(shop.Phase);
            RefreshStats();
        }

        private void OnDisable()
        {
            if (whiteboxOverlay) whiteboxOverlay.SuppressModalAndTopHud = false;
            if (shop)
            {
                shop.OnPhaseChanged -= ShowPhase;
                shop.OnStatsChanged -= RefreshStats;
            }
            topBar.SetActive(false);
            closingModal.SetActive(false);
            stickerPickModal.SetActive(false);
            demoCompleteModal.SetActive(false);
        }

        private void LateUpdate()
        {
            if (!shop.IsModalPhase && (blackout != shop.IsBlackout || closing != shop.IsClosing)) RefreshStats();
        }

        private void ShowPhase(ShopPhase phase)
        {
            topBar.SetActive(!shop.IsModalPhase);
            closingModal.SetActive(phase == ShopPhase.ClosingSummary);
            stickerPickModal.SetActive(phase == ShopPhase.StickerPick);
            demoCompleteModal.SetActive(phase == ShopPhase.DemoComplete);
            switch (phase)
            {
                case ShopPhase.ClosingSummary: ShowClosing(); break;
                case ShopPhase.StickerPick: ShowChoices(); break;
                case ShopPhase.DemoComplete:
                    string list = "";
                    foreach (var sticker in shop.ActiveStickers) list += $"  《{sticker.displayName}》";
                    summaryText.text = $"总零钱  {shop.Money} 元     ｜     奇谭印章  {shop.WeirdStamps} 枚\n\n已贴店规贴纸\n{(list.Length == 0 ? "暂无" : list)}";
                    break;
            }
        }

        private void RefreshStats()
        {
            if (shop.IsModalPhase) return;
            blackout = shop.IsBlackout;
            closing = shop.IsClosing;
            bool preparing = shop.Phase == ShopPhase.PreOpen;
            string phase = preparing ? "开店前" : closing ? "打烊中" : "营业中";
            dayPhaseText.text = $"第 {shop.DayIndex} 晚 · {phase}";
            moneyText.text = $"零钱  {shop.Money} 元";
            stampsText.text = $"奇谭印章  {shop.WeirdStamps}";
            servedText.text = $"接待  {shop.ServedCount} / {shop.WaveTarget}";
            weatherText.text = blackout ? "暴雨停电夜" : "霓虹夜";
            controlsText.text = (preparing ? "到门牌按 F 开店" : "门牌 F 提前打烊") +
                "    ｜    WASD 移动    F 交互 / 长按打包    左键投掷 / 捏鸡    右键轻放    Tab 停电夜    R 重置本晚";
            int count = shop.ActiveStickers.Count;
            stickerCountText.text = $"店规贴纸  {count}";
            for (int index = 0; index < stickerBadgeRoots.Length; index++)
            {
                var badge = stickerBadgeRoots[index];
                badge.gameObject.SetActive(index < count);
                if (index >= count) continue;
                var sticker = shop.ActiveStickers[index];
                badge.color = sticker.badgeColor;
                badgeLabels[index].text = sticker.displayName;
            }
        }

        private void ShowClosing()
        {
            closingTitleText.text = $"第 {shop.DayIndex} 晚 · 打烊手账";
            closingStatsText.text = $"本晚零钱 +{shop.NightMoney}元（总计 {shop.Money}元） ｜ 奇谭印章 +{shop.NightStamps}（总计 {shop.WeirdStamps}）\n" +
                $"接待 {shop.NightServed} 位（完美 {shop.NightPerfectCount} 位）";
            closingNextLabel.text = shop.DayIndex == 3 && !shop.IsEndlessMode ? "查看 3 晚手账总结 →" : "抽取店铺新规贴纸 →";
            var reviews = shop.NightReviews;
            int start = Mathf.Max(0, reviews.Count - reviewCards.Length);
            for (int index = 0; index < reviewCards.Length; index++)
            {
                bool filled = start + index < reviews.Count;
                reviewCards[index].SetActive(filled || index == 0);
                if (!filled)
                {
                    if (index == 0) reviewLabels[index].text = "今晚提前收工，泡碗泡面早点睡！";
                    continue;
                }
                var review = reviews[start + index];
                reviewLabels[index].text = $"{review.CustomerName}：「{review.Quip}」 (+{review.Money}元)";
            }
        }

        private void ShowChoices()
        {
            var choices = shop.CurrentStickerChoices;
            for (int index = 0; index < stickerCards.Length; index++)
            {
                var slot = stickerCards[index];
                slot.card.gameObject.SetActive(index < choices.Count);
                if (index >= choices.Count) continue;
                var sticker = choices[index];
                slot.stripe.color = sticker.badgeColor;
                slot.archetype.text = sticker.archetype switch
                {
                    StickerArchetype.TapeCult => "胶带邪教流",
                    StickerArchetype.BlackMarket => "黑心临期流",
                    StickerArchetype.LateWarmth => "深夜暖胃流",
                    StickerArchetype.WeirdMagnet => "奇谭磁铁流",
                    StickerArchetype.RetroAppliance => "复古家电流",
                    _ => "跨流派王牌"
                };
                slot.title.text = sticker.displayName;
                slot.rule.text = sticker.description;
                slot.quip.text = sticker.flavorQuip;
            }
        }
    }
}
