using UnityEngine;
using UnityEngine.UI;

namespace UniversalVarietyStore.Wasteland
{
    public sealed class WastelandHudController : MonoBehaviour
    {
        [SerializeField] private WastelandResourceBank bank = null;
        [SerializeField] private WastelandTimeController clock = null;
        [SerializeField] private WastelandGridBoard board = null;
        [SerializeField] private TabletopDragController input = null;
        [SerializeField] private HitstopManager effects = null;
        [SerializeField] private Button buy = null;
        [SerializeField] private Button wiringToggle = null;
        [SerializeField] private Text wiringLabel = null;
        [SerializeField] private Image wiringBorder = null;
        [SerializeField] private Text coins = null;
        [SerializeField] private Text scrap = null;
        [SerializeField] private Text deployed = null;
        [SerializeField] private Text speed = null;
        [SerializeField] private Text materials = null;
        [SerializeField] private TextMesh threat = null;
        [SerializeField] private MaliceDirector director = null;
        [SerializeField] private Button rally = null;
        [SerializeField] private TextMesh[] stageLabels = null;
        [SerializeField] private TextMesh[] notices = null;
        private static Font font;

        private static Font EnsureFont()
        {
            if (!font)
                font = Font.CreateDynamicFontFromOSFont(new[]
                {
                    "Microsoft YaHei", "PingFang SC", "Hiragino Sans GB", "Noto Sans CJK SC", "SimHei", "Arial"
                }, 72);
            return font;
        }

        private void Awake()
        {
            EnsureFont();
            foreach (var text in GetComponentsInChildren<Text>(true)) text.font = font;
            foreach (var label in stageLabels) BindFont(label);
            foreach (var notice in notices) BindFont(notice);
        }

        internal static void BindFont(TextMesh label)
        {
            if (!label) return;
            var f = EnsureFont();
            label.font = f;
            label.GetComponent<MeshRenderer>().sharedMaterial = f.material;
        }

        private void OnEnable()
        {
            buy.onClick.AddListener(BuyPack);
            wiringToggle.onClick.AddListener(board.ToggleWiringView);
            rally.onClick.AddListener(director.Sortie);
            director.ThreatChanged += RefreshThreat;
            board.WiringViewChanged += Refresh;
            bank.Changed += Refresh;
            bank.ProductReceived += ShowProduct;
            board.DeploymentChanged += Refresh;
            clock.ModeChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            buy.onClick.RemoveListener(BuyPack);
            wiringToggle.onClick.RemoveListener(board.ToggleWiringView);
            rally.onClick.RemoveListener(director.Sortie);
            director.ThreatChanged -= RefreshThreat;
            board.WiringViewChanged -= Refresh;
            bank.Changed -= Refresh;
            bank.ProductReceived -= ShowProduct;
            board.DeploymentChanged -= Refresh;
            clock.ModeChanged -= Refresh;
        }

        private void OnDestroy()
        {
            Destroy(font);
            font = null;
        }

        private void BuyPack()
        {
            var slot = (RectTransform)buy.transform;
            input.BuyPack(RectTransformUtility.WorldToScreenPoint(null, slot.TransformPoint(slot.rect.center)));
        }

        private void ShowProduct(PayloadKind kind, int amount, int reward)
        {
            bool loot = kind == PayloadKind.MonsterMaterial;
            string message = kind == PayloadKind.SteelPlate ? $"钢板 +{amount}" :
                $"{(loot ? "素材" : "装备")} +{amount} (+{reward}币)";
            effects.AddText(board.WarehousePosition + Vector3.up * .7f, message,
                loot ? new Color32(216, 168, 255, 255) : new Color32(255, 214, 109, 255));
            ProceduralSfx.Play(Sfx.Coin);
        }

        private void RefreshThreat()
        {
            threat.text = director.InBattle ? "敌袭交战中" :
                director.Seconds > 0 ? $"倒计时 {director.Seconds}s" : "威胁：暂无";
            rally.gameObject.SetActive(director.InBattle && !board.WiringView);
            rally.interactable = !clock.Paused;
        }

        private void Refresh()
        {
            RefreshThreat();
            materials.text = $"素材 {bank.MonsterMaterials}";
            coins.text = $"废土币  {bank.Coins}";
            scrap.text = $"废铁 {bank.Scrap}  钢板 {bank.SteelPlates}  装备 {bank.ArmoryGear}";
            deployed.text = $"建筑{board.DeployedCount}  居民{board.ResidentCount}";
            speed.text = clock.Current switch
            {
                WastelandTimeController.Mode.Paused => "已暂停",
                WastelandTimeController.Mode.Hitstop => "顿帧",
                WastelandTimeController.Mode.DeploySlowMo when input.IsWiring => "连线规划  0.25x",
                WastelandTimeController.Mode.DeploySlowMo => input.MovingResident
                    ? $"营地调派  {Time.timeScale:0.##}x" : $"移至空格  {Time.timeScale:0.##}x",
                _ => board.WiringView ? "布线中  1x" : "正常  1x"
            };
            wiringLabel.text = board.WiringView ? "退出布线" : "布线视图";
            wiringBorder.color = board.WiringView ? new Color32(95, 232, 255, 255) : new Color32(175, 133, 89, 255);
            wiringLabel.color = board.WiringView ? wiringBorder.color : new Color32(243, 230, 204, 255);
            buy.interactable = bank.CanBuyPack && !clock.Paused && !board.WiringView;
        }

        private void LateUpdate()
        {
            var entries = effects.FloatingTexts;
            for (int i = 0; i < notices.Length; i++)
            {
                var notice = notices[i];
                bool visible = i < entries.Count;
                if (notice.gameObject.activeSelf != visible) notice.gameObject.SetActive(visible);
                if (!visible) continue;
                var entry = entries[i];
                notice.text = entry.Text;
                notice.transform.position = entry.WorldPosition + Vector2.up * (.28f * i);
                Color color = entry.Color;
                color.a = 1 - entry.Progress * entry.Progress;
                notice.color = color;
            }
        }
    }
}
