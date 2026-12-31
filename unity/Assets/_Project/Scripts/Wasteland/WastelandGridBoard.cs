using System;
using System.Collections.Generic;
using UnityEngine;

namespace UniversalVarietyStore.Wasteland
{
    public sealed class WastelandGridBoard : MonoBehaviour
    {
        public const int Columns = 11;
        public const int Rows = 5;
        public const float Pitch = 1.92f;
        public const float MaxWireRadius = Pitch * 2.5f;
        public const float Width = Columns * Pitch;
        public const float Height = Rows * Pitch;
        public static readonly Vector2Int CoreCell = new(Columns / 2, Rows / 2);

        [SerializeField] private WastelandArtSetSO art = null;
        [SerializeField] private GridEntity warehouse = null;
        [SerializeField] private GridEntity entityPrefab = null;
        [SerializeField] private CampSurvivorAgent survivorPrefab = null;
        [SerializeField] private TabletopEntityCard orePrefab = null;
        [SerializeField] private WastelandResourceBank bank = null;
        [SerializeField] private SpriteRenderer[] frames = null;
        [SerializeField] private SpriteRenderer ghost = null;
        [SerializeField] private WastelandTimeController clock = null;
        [SerializeField] private LineRenderer wireRadiusRing = null;
        [SerializeField] private LineRenderer wirePreviewLine = null;
        [SerializeField] private SpriteRenderer blueprintBackdrop = null;
        [SerializeField] private SpriteRenderer blueprintGrid = null;
        private readonly List<RaiderAgent> raiders = new();
        internal IReadOnlyList<CampSurvivorAgent> Residents => residents;
        internal int EnemyCount => raiders.Count;
        internal WastelandResourceBank Bank => bank;
        internal event Action BattleCleared;
        private readonly List<WireLink> wires = new();
        private GridEntity previewSource;
        private readonly GridEntity[,] occupants = new GridEntity[Columns, Rows];
        private readonly List<CampSurvivorAgent> residents = new();

        public event Action DeploymentChanged;
        public event Action WiringViewChanged;
        public bool WiringView { get; private set; }
        public int DeployedCount { get; private set; }
        public int ResidentCount => residents.Count;
        public Vector3 WarehousePosition => warehouse.transform.position;

        private void Awake()
        {
            occupants[CoreCell.x, CoreCell.y] = warehouse;
            warehouse.Place(this, CardKind.Warehouse, CoreCell);
            wirePreviewLine.sharedMaterial = art.conveyorMaterial;
        }

        // 同一波优先分散，再按军械台、熔炉、矿脉的顺序重用目标。
        internal GridEntity PriorityTarget(bool spread = false)
        {
            GridEntity best = warehouse;
            GridEntity free = warehouse;
            foreach (var site in occupants)
            {
                if (!site || site.IsDamaged) continue;
                if (site.Kind > best.Kind) best = site;
                if (spread && site.Kind > free.Kind && !raiders.Exists(enemy => enemy.TargetSite == site))
                    free = site;
            }
            return free == warehouse ? best : free;
        }

        internal void RegisterRaider(RaiderAgent enemy) => raiders.Add(enemy);

        internal RaiderAgent NearestEnemy(Vector3 point, float radius = float.PositiveInfinity)
        {
            RaiderAgent nearest = null;
            foreach (var enemy in raiders)
            {
                float distance = Vector3.Distance(point, enemy.transform.position);
                if (distance > radius) continue;
                nearest = enemy;
                radius = distance;
            }
            return nearest;
        }

        internal void Defeat(RaiderAgent enemy)
        {
            raiders.Remove(enemy);
            SendToWarehouse(enemy.transform.position, PayloadKind.MonsterMaterial, 1);
            clock.TriggerHitstop(.055f);
            if (raiders.Count == 0) BattleCleared?.Invoke();
        }

        internal void ReleaseWorkers(GridEntity site)
        {
            foreach (var resident in residents) resident.LeaveSite(site);
        }

        internal void Dismantle(GridEntity site)
        {
            for (int i = wires.Count - 1; i >= 0; i--)
                if (wires[i].From == site || wires[i].To == site) RemoveWire(wires[i]);
            occupants[site.Cell.x, site.Cell.y] = null;
            SendToWarehouse(site.transform.position, PayloadKind.Scrap, 2);
            Destroy(site.gameObject);
            DeployedCount--;
            DeploymentChanged?.Invoke();
        }

        private void SendToWarehouse(Vector3 origin, PayloadKind payload, int amount)
        {
            var card = Instantiate(orePrefab, origin, Quaternion.identity, transform);
            card.LaunchPayload(payload, bank, warehouse, WarehousePosition, amount);
        }

        public void ToggleWiringView() => SetWiringView(!WiringView);

        public void SetWiringView(bool enabled)
        {
            if (WiringView == enabled) return;
            WiringView = enabled;
            if (!enabled && previewSource) EndWirePreview();
            // 先让输入层把手中的建筑放回，再按恢复后的占用重算绕行。
            WiringViewChanged?.Invoke();
            blueprintBackdrop.enabled = enabled;
            blueprintGrid.enabled = enabled;
            foreach (var entity in occupants)
                if (entity) entity.SetBlueprintVisible(enabled);
            foreach (var link in wires)
            {
                if (enabled) WireLink.DrawOrthogonalCurve(link.Line, this, link.From, link.To, default, true);
                link.SetVisible(enabled);
            }
        }

        public static Vector3 Center(int x, int y) =>
            new((x - (Columns - 1) * .5f) * Pitch, (y - (Rows - 1) * .5f) * Pitch, 0);

        public GridEntity Occupant(Vector2Int cell) => occupants[cell.x, cell.y];

        internal Vector3 CellCenter(Vector2Int cell) => transform.TransformPoint(Center(cell.x, cell.y));

        private bool TryCell(Vector3 world, out Vector2Int cell)
        {
            Vector3 local = transform.InverseTransformPoint(world) / Pitch;
            cell = new Vector2Int(Mathf.FloorToInt(local.x + Columns * .5f),
                Mathf.FloorToInt(local.y + Rows * .5f));
            return Inside(cell.x, cell.y);
        }

        internal static bool Inside(int x, int y) => x >= 0 && x < Columns && y >= 0 && y < Rows;

        public void Highlight(CardKind kind)
        {
            Color tint = art.Appearance(kind).tint;
            tint.a = .30f;
            ghost.color = tint;
        }

        public void Preview(Vector3 world, bool overUI)
        {
            bool inside = TryCell(world, out var cell);
            if (overUI || !inside)
            {
                ClearPreview();
                return;
            }
            int index = 0;
            for (int y = cell.y - 1; y <= cell.y + 1; y++)
            for (int x = cell.x - 1; x <= cell.x + 1; x++)
            {
                var frame = frames[index++];
                if (!Inside(x, y))
                {
                    frame.enabled = false;
                    continue;
                }
                Color tint = occupants[x, y] ? new Color32(255, 121, 107, 174) : new Color32(141, 248, 187, 145);
                tint.a = Mathf.MoveTowards(frame.enabled ? frame.color.a : 0, tint.a, Time.unscaledDeltaTime * 7);
                frame.color = tint;
                frame.transform.localPosition = Center(x, y);
                frame.enabled = true;
            }
            ghost.enabled = !Occupant(cell);
            if (ghost.enabled) ghost.transform.localPosition = Center(cell.x, cell.y);
        }

        public void ClearPreview()
        {
            ghost.enabled = false;
            foreach (var frame in frames) frame.enabled = false;
        }

        public bool TryDeploy(CardKind kind, Vector3 world)
        {
            if (!TryCell(world, out var cell)) return false;
            if (kind == CardKind.Survivor)
            {
                var resident = Instantiate(survivorPrefab, transform);
                residents.Add(resident);
                resident.Settle(this, ClampResident(world));
                DeploymentChanged?.Invoke();
                return true;
            }
            if (Occupant(cell)) return false;
            var entity = Instantiate(entityPrefab, transform);
            occupants[cell.x, cell.y] = entity;
            entity.Landed += OnLanded;
            entity.Place(this, kind, cell);
            DeployedCount++;
            DeploymentChanged?.Invoke();
            return true;
        }

        internal bool HasWorker(GridEntity site)
        {
            foreach (var resident in residents)
                if (resident.IsBoosting(site)) return true;
            return false;
        }

        internal void LaunchProduct(GridEntity source, PayloadKind payload)
        {
            var target = source.Output.NextTarget(payload);
            var card = Instantiate(orePrefab, source.transform.position, Quaternion.identity, transform);
            card.LaunchPayload(payload, bank, target ? target : warehouse, WarehousePosition);
        }

        // 半径按格心计算，不让工位偏移或端口朝向影响连通性。
        private static bool InRange(Vector2Int a, Vector2Int b) =>
            Vector2Int.Distance(a, b) * Pitch <= MaxWireRadius;

        public bool CanConnect(GridEntity from, GridEntity to, out string reason)
        {
            if (!from || !from.IsPlaced || from.Kind == CardKind.Warehouse) reason = "无输出端口";
            else if (!to || !to.IsPlaced) reason = "请选择目标建筑";
            else if (from == to || from.Kind == to.Kind) reason = "不能连接同类建筑";
            else if (to.Kind != CardKind.Warehouse && !to.Uses(from.Product)) reason = "原料不兼容";
            else if (from.Output.ConnectsTo(to)) reason = "已连接";
            else if (from.Output.Full) reason = "输出已满";
            else if (!InRange(from.Cell, to.Cell)) reason = "连线超距";
            else reason = null;
            return reason == null;
        }

        public void BeginWirePreview(GridEntity from)
        {
            previewSource = from;
            var center = CellCenter(from.Cell);
            const int segments = 64;
            wireRadiusRing.positionCount = segments;
            for (int i = 0; i < segments; i++)
            {
                float angle = 2 * Mathf.PI * i / segments;
                var offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * MaxWireRadius;
                wireRadiusRing.SetPosition(i, center + offset);
            }
            wireRadiusRing.enabled = true;
        }

        public void UpdateWirePreview(Vector3 pointer, GridEntity hoverTarget)
        {
            bool valid = CanConnect(previewSource, hoverTarget, out _);
            var target = hoverTarget == previewSource ? null : hoverTarget;
            WireLink.DrawOrthogonalCurve(wirePreviewLine, this, previewSource, target, pointer, valid);
            wirePreviewLine.enabled = true;
        }

        public void EndWirePreview()
        {
            previewSource = null;
            wireRadiusRing.enabled = wirePreviewLine.enabled = false;
        }

        public bool TryAddWire(GridEntity from, GridEntity to, out string feedback)
        {
            if (!CanConnect(from, to, out feedback)) return false;
            var line = Instantiate(wirePreviewLine, transform);
            line.name = "WireLink";
            line.sortingOrder = wirePreviewLine.sortingOrder - 1;
            var link = new WireLink(from, to, line);
            WireLink.DrawOrthogonalCurve(line, this, from, to, default, true);
            link.SetVisible(WiringView);
            wires.Add(link);
            from.Output.SetConnected(link, true);
            feedback = "铺设传送带";
            ProceduralSfx.Play(Sfx.Place);
            return true;
        }

        public void RemoveWire(WireLink link)
        {
            wires.Remove(link);
            link.From.Output.SetConnected(link, false);
            Destroy(link.Line.gameObject);
        }

        public WireLink FindWireAt(Vector3 point, float maxDist = .28f)
        {
            WireLink nearest = null;
            foreach (var link in wires)
            {
                float distance = link.DistanceTo(point);
                if (distance > maxDist) continue;
                maxDist = distance;
                nearest = link;
            }
            return nearest;
        }

        private void CutDistantLinks(GridEntity moving)
        {
            bool cut = false;
            for (int i = wires.Count - 1; i >= 0; i--)
            {
                var link = wires[i];
                if (link.From != moving && link.To != moving) continue;
                var other = link.From == moving ? link.To : link.From;
                if (InRange(moving.Cell, other.Cell)) continue;
                RemoveWire(link);
                cut = true;
            }
            if (cut) ShowCut(moving.transform.position + Vector3.up * .7f, "连线超距断开");
        }

        internal void ShowCut(Vector3 point, string message)
        {
            HitstopManager.Instance.AddText(point, message, new Color32(255, 210, 122, 255));
            ProceduralSfx.Play(Sfx.Tape);
        }

        public bool TryBeginRelocate(GridEntity entity)
        {
            if (entity.Kind == CardKind.Warehouse || entity.IsDamaged) return false;
            occupants[entity.Cell.x, entity.Cell.y] = null;
            entity.Lift();
            Highlight(entity.Kind);
            return true;
        }

        public void CommitRelocate(GridEntity entity, Vector3 world, bool canDrop)
        {
            var destination = entity.Cell;
            if (canDrop && TryCell(world, out var cell) && !Occupant(cell)) destination = cell;
            occupants[destination.x, destination.y] = entity;
            entity.SetDown(destination);
            CutDistantLinks(entity);
            foreach (var resident in residents) resident.OnRelocated(entity);
        }

        internal void ToggleMining(GridEntity mine)
        {
            if (mine.Miner)
            {
                mine.Miner.Wander();
                return;
            }
            CampSurvivorAgent nearest = null;
            float best = float.PositiveInfinity;
            foreach (var resident in residents)
            {
                if (!resident.Available) continue;
                float distance = (resident.transform.position - mine.transform.position).sqrMagnitude;
                if (distance >= best) continue;
                nearest = resident;
                best = distance;
            }
            if (nearest) nearest.Assign(mine);
            else HitstopManager.Instance.AddText(mine.transform.position + Vector3.up * .8f,
                ResidentCount == 0 ? "需要幸存者" : "暂无空闲幸存者", new Color32(255, 210, 122, 255));
        }

        internal void Dispatch(CampSurvivorAgent resident, Vector3 world, bool canDrop)
        {
            bool inside = TryCell(world, out var cell);
            if (!canDrop || !inside)
            {
                resident.CancelDrag();
                return;
            }
            resident.Drop(ClampResident(world));
            var site = Occupant(cell);
            if (site && !site.IsDamaged && (site.IsWorkshop || site.Kind == CardKind.Mine)) resident.Assign(site);
            else resident.Wander();
        }

        internal GridEntity NearestWorkshop(Vector3 position)
        {
            GridEntity nearest = null;
            float best = float.PositiveInfinity;
            foreach (var entity in occupants)
            {
                if (!entity || !entity.IsWorkshop || entity.IsDamaged) continue;
                float distance = (position - entity.transform.position).sqrMagnitude;
                if (distance >= best) continue;
                nearest = entity;
                best = distance;
            }
            return nearest;
        }

        internal Vector3 ClampToBoard(Vector3 world, Vector2 size)
        {
            Vector3 local = transform.InverseTransformPoint(world);
            float x = (Width - size.x) * .5f;
            float y = (Height - size.y) * .5f;
            return transform.TransformPoint(Mathf.Clamp(local.x, -x, x), Mathf.Clamp(local.y, -y, y), 0);
        }

        private Vector3 ClampResident(Vector3 world) =>
            ClampToBoard(world, new Vector2(CampSurvivorAgent.Width, CampSurvivorAgent.Height));

        internal Vector3 RoamPoint(CampSurvivorAgent resident)
        {
            Vector3 candidate = resident.transform.position;
            for (int i = 0; i < 8; i++)
            {
                var offset = new Vector3(UnityEngine.Random.Range(-3f, 3f), UnityEngine.Random.Range(-2f, 2f));
                candidate = ClampResident(resident.transform.position + offset);
                if ((candidate - resident.transform.position).sqrMagnitude > 1 && Clearance(candidate, resident) > 1.4f)
                    break;
            }
            return candidate;
        }

        // 首位工人站在垫心；同一作坊还有人来时，沿用周边空位选择。
        internal Vector3 WorkPoint(GridEntity site, CampSurvivorAgent resident)
        {
            Vector3 pad = site.WorkPadPosition;
            if (!site.IsWorkshop || !residents.Exists(other => other != resident && other.Destination == pad))
                return pad;
            Vector3 origin = site.transform.position;
            Vector3 best = origin;
            float bestScore = float.NegativeInfinity;
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4;
                var offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * (i % 2 == 0 ? 1.46f : 1.94f);
                Vector3 point = ClampResident(origin + offset);
                float score = Mathf.Min(1.45f, Clearance(point, resident))
                    - .08f * Vector3.Distance(point, resident.transform.position);
                if (score <= bestScore) continue;
                bestScore = score;
                best = point;
            }
            return best;
        }

        private float Clearance(Vector3 point, CampSurvivorAgent self)
        {
            float distance = float.PositiveInfinity;
            foreach (var entity in occupants)
                if (entity) distance = Mathf.Min(distance, Vector3.Distance(entity.transform.position, point));
            foreach (var resident in residents)
                if (resident != self) distance = Mathf.Min(distance, Vector3.Distance(resident.Destination, point));
            return distance;
        }

        private void OnLanded() => clock.TriggerHitstop(.045f);
    }
}
