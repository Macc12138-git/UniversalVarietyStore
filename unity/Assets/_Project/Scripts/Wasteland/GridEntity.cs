using UnityEngine;
using UnityEngine.Rendering;

namespace UniversalVarietyStore.Wasteland
{
    public enum CardKind { Warehouse, Mine, Furnace, Armory, Survivor, Scrap, Pack, Raider, Malice }

    public sealed class GridEntity : MonoBehaviour
    {
        [SerializeField] private WastelandArtSetSO art = null;
        [SerializeField] private SpriteRenderer header = null;
        [SerializeField] private SpriteRenderer icon = null;
        [SerializeField] private TextMesh label = null;
        [SerializeField] private TextMesh miningStatus = null;
        [SerializeField] private CardJuiceAnimator juice = null;
        [SerializeField] private SortingGroup sorting = null;
        [SerializeField] private Transform workPad = null;
        [SerializeField] private GameObject progressBar = null;
        [SerializeField] private Transform progressFill = null;
        [SerializeField] private WirePort outputPort = null;
        [SerializeField] private SpriteRenderer blueprintOverlay = null;
        [SerializeField] private CardHealthView health = null;
        public const int MaxHp = 100;
        public int Hp { get; private set; } = MaxHp;
        public bool IsDamaged => Hp == 0;
        private const int Capacity = 3;
        private const float ProcessSeconds = 3f;
        private WastelandGridBoard board;
        private int buffered;
        private float processingTime;
        private bool boosted;
        private float progress;
        internal WirePort Output => outputPort;
        internal Vector3 WorkPadPosition => workPad.position;

        public CardKind Kind { get; private set; }
        public Vector2Int Cell { get; private set; }
        public bool IsPlaced { get; private set; }
        public bool IsWorkshop => Kind is CardKind.Furnace or CardKind.Armory;
        public CampSurvivorAgent Miner { get; private set; }

        internal PayloadKind Product => Kind switch
        {
            CardKind.Mine => PayloadKind.Scrap,
            CardKind.Furnace => PayloadKind.SteelPlate,
            CardKind.Armory => PayloadKind.Gear,
            _ => throw new System.InvalidOperationException("反应炉没有产物")
        };

        public void Place(WastelandGridBoard board, CardKind kind, Vector2Int cell)
        {
            this.board = board;
            Kind = kind;
            SetDown(cell);
            (label.text, icon.sprite, header.color) = art.Appearance(kind);
            blueprintOverlay.color = kind switch
            {
                CardKind.Mine => new Color32(78, 139, 184, 148),
                CardKind.Furnace => new Color32(222, 108, 64, 148),
                CardKind.Armory => new Color32(75, 168, 163, 148),
                CardKind.Warehouse => new Color32(224, 163, 59, 148),
                _ => throw new System.ArgumentOutOfRangeException(nameof(kind))
            };
            SetBlueprintVisible(board.WiringView);
            if (kind == CardKind.Warehouse) return;
            label.characterSize = .215f * 10 / label.fontSize;
            WastelandHudController.BindFont(label);
            WastelandHudController.BindFont(miningStatus);
            miningStatus.gameObject.SetActive(true);
            if (kind == CardKind.Mine) SetMiner(null);
            else RefreshWorkshop();
            juice.HeightZ = .85f;
        }

        internal void SetBlueprintVisible(bool visible) => blueprintOverlay.enabled = visible;

        internal bool Uses(PayloadKind payload) =>
            (Kind == CardKind.Furnace && payload == PayloadKind.Scrap) ||
            (Kind == CardKind.Armory && payload == PayloadKind.SteelPlate);

        public bool CanAccept(PayloadKind payload) => IsPlaced && !IsDamaged && buffered < Capacity && Uses(payload);

        internal void TakeDamage(int damage)
        {
            Strike();
            health.Flash();
            Hp = Mathf.Max(0, Hp - damage);
            if (Kind == CardKind.Warehouse && Hp == 0) Hp = MaxHp;
            health.Show(Hp, MaxHp);
            if (!IsDamaged) return;

            board.ReleaseWorkers(this);
            boosted = false;
            health.SetRuined(true);
            header.color = new Color32(116, 30, 27, 255);
            miningStatus.characterSize = .153f * 10 / miningStatus.fontSize;
            miningStatus.text = "已损毁 · 点此修拆";
        }

        public bool Repair(int cost)
        {
            if (!IsDamaged || !board.Bank.TrySpendScrap(cost)) return false;
            Hp = MaxHp;
            health.SetRuined(false);
            health.Show(Hp, MaxHp);
            header.color = art.Appearance(Kind).tint;
            miningStatus.characterSize = .195f * 10 / miningStatus.fontSize;
            if (IsWorkshop) RefreshWorkshop();
            else SetMiner(null);
            juice.HappyHop();
            return true;
        }

        public void Dismantle()
        {
            if (IsDamaged) board.Dismantle(this);
        }

        public bool ReceivePayload(PayloadKind payload)
        {
            if (!CanAccept(payload)) return false;
            buffered++;
            RefreshWorkshop();
            juice.Squash();
            ProceduralSfx.Play(Sfx.Place, .35f);
            return true;
        }

        private void RefreshWorkshop()
        {
            string action = buffered == 0 ? "待料" : Kind == CardKind.Furnace ? "冶炼" : "锻造";
            string prefix = boosted && buffered > 0 ? "⚡" : "";
            miningStatus.text = $"{prefix}{action} {buffered}/{Capacity}";
        }

        private void Process()
        {
            bool onPad = board.HasWorker(this);
            if (boosted != onPad)
            {
                boosted = onPad;
                RefreshWorkshop();
            }
            processingTime += Time.deltaTime * (boosted ? 2 : 1);
            if (processingTime >= ProcessSeconds)
            {
                buffered--;
                processingTime = buffered > 0 ? processingTime - ProcessSeconds : 0;
                RefreshWorkshop();
                Strike();
                board.LaunchProduct(this, Product);
            }
            ReportProgress(processingTime / ProcessSeconds);
        }

        internal void SetMiner(CampSurvivorAgent miner)
        {
            Miner = miner;
            miningStatus.text = miner ? "开采中" : "点击开采";
            header.color = miner ? new Color32(119, 74, 22, 255) : art.Appearance(Kind).tint;
            juice.SetHighlighted(miner);
        }

        internal void Lift()
        {
            IsPlaced = false;
            workPad.gameObject.SetActive(false);
            juice.HeightZ = .42f;
            juice.UseUnscaledTime = true;
            juice.SetHighlighted(true);
            juice.Squash();
        }

        internal void SetDown(Vector2Int cell)
        {
            Cell = cell;
            bool hasPad = Kind == CardKind.Mine || IsWorkshop;
            // 将卡面和工位一起排在同一个格内，最下一行也留有站位。
            var center = WastelandGridBoard.Center(cell.x, cell.y);
            transform.localPosition = center + (hasPad ? Vector3.up * .38f : Vector3.zero);
            // 工位会抬高卡面，反应炉还有单独缩放；蓝图始终对齐实际占地。
            blueprintOverlay.transform.localPosition = center - transform.localPosition;
            blueprintOverlay.size = Vector2.one * (1.68f / transform.localScale.x);
            workPad.gameObject.SetActive(hasPad);
            IsPlaced = true;
            juice.UseUnscaledTime = false;
            juice.SetHighlighted(Miner);
        }

        internal void Strike()
        {
            juice.Squash();
            juice.Shake();
        }

        internal void ReportProgress(float value) => progress = value;

        private void LateUpdate()
        {
            sorting.sortingOrder = !IsPlaced ? 900 : board.WiringView ? 480 :
                200 - Mathf.RoundToInt(transform.position.y * 20);
            bool visible = IsPlaced && !IsDamaged && progress > 0;
            if (progressBar.activeSelf != visible) progressBar.SetActive(visible);
            if (visible) progressFill.localScale = new Vector3(progress, 1, 1);
            progress = 0;
        }

        private void Update()
        {
            if (!IsPlaced || IsDamaged) return;
            if (buffered > 0) Process();
            if (juice.HeightZ <= 0) return;
            juice.HeightZ = Mathf.MoveTowards(juice.HeightZ, 0, Time.deltaTime * 8);
            if (juice.HeightZ > 0) return;
            juice.Squash();
            ProceduralSfx.Play(Sfx.Impact);
            Landed?.Invoke();
            Landed = null;
        }

        public event System.Action Landed;
    }
}
