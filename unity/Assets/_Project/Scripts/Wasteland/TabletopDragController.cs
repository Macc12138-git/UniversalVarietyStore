using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace UniversalVarietyStore.Wasteland
{
    // 在 EventSystem 当帧更新指针后再判断是否命中顶栏。
    [DefaultExecutionOrder(100)]
    public sealed class TabletopDragController : MonoBehaviour
    {
        [SerializeField] private Camera worldCamera = null;
        [SerializeField] private WastelandTimeController clock = null;
        [SerializeField] private WastelandGridBoard board = null;
        [SerializeField] private WastelandResourceBank bank = null;
        [SerializeField] private MaliceDirector director = null;
        [SerializeField] private BoxCollider2D threatBadge = null;
        [SerializeField] private DamageChoicePanel choices = null;
        [SerializeField] private TabletopCardPack packPrefab = null;
        [SerializeField] private Transform[] dropPoints = null;
        private TabletopEntityCard held;
        private TabletopCardPack pack;
        private Vector3 packOrigin;
        private Vector2 packSize;
        private GridEntity building;
        private GridEntity wiringSource;
        private WireLink pressedWire;
        private CampSurvivorAgent resident;
        private Vector3 pressPoint;
        private SortingGroup lifted;
        private const float DragThreshold = .18f;
        private bool HasPress => held || building || resident || pack || IsWiring || pressedWire != null;
        public bool IsWiring => wiringSource;
        public bool MovingResident => resident || (held && held.Kind == CardKind.Survivor);
        private int purchased;

        public void BuyPack(Vector2 slotCenter)
        {
            if (!bank.TryBuyPack() || dropPoints == null || dropPoints.Length == 0) return;
            int slot = purchased % dropPoints.Length;
            Vector3 start = worldCamera.ScreenToWorldPoint(new Vector3(slotCenter.x, slotCenter.y,
                -worldCamera.transform.position.z));
            var pack = Instantiate(packPrefab, dropPoints[slot]);
            purchased++;
            pack.Drop(purchased, start);
        }

        private void OnEnable() => board.WiringViewChanged += CancelPress;

        private void OnDisable() => board.WiringViewChanged -= CancelPress;

        private void CancelPress()
        {
            choices.Close();
            if (HasPress) Release(false, default);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.tabKey.wasPressedThisFrame) board.ToggleWiringView();
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            {
                clock.TogglePause();
                if (clock.Paused) CancelPress();
            }
            var mouse = Mouse.current;
            if (clock.Paused || mouse == null) return;
            var button = mouse.leftButton;
            if (!HasPress && !button.wasPressedThisFrame) return;
            bool overUI = EventSystem.current.IsPointerOverGameObject();
            Vector3 point = mouse.position.ReadValue();
            point.z = -worldCamera.transform.position.z;
            point = worldCamera.ScreenToWorldPoint(point);
            if (!HasPress && !overUI) Press(point);
            if (!HasPress) return;
            bool moved = (point - pressPoint).sqrMagnitude > DragThreshold * DragThreshold;
            if (pressedWire != null && moved)
            {
                pressedWire = null;
                return;
            }
            if (!IsWiring && !held && !lifted && moved) BeginDrag();
            if (!button.isPressed)
            {
                Release(!overUI, point);
                return;
            }
            if (IsWiring)
            {
                board.UpdateWirePreview(point, overUI ? null : WireTarget(point));
                return;
            }
            if (pack && lifted)
            {
                pack.transform.position = board.ClampToBoard(point, packSize);
                return;
            }
            if (held) held.Follow(point);
            else if (lifted) lifted.transform.position = point;
            else return;
            if (!MovingResident) board.Preview(point, overUI);
        }

        private static GridEntity WireTarget(Vector3 point)
        {
            foreach (var hit in Physics2D.OverlapPointAll(point))
            {
                if (hit.TryGetComponent<GridEntity>(out var entity) && entity.IsPlaced) return entity;
            }
            return null;
        }

        private void Press(Vector3 point)
        {
            pressPoint = point;
            if (board.WiringView)
            {
                var source = WireTarget(point);
                if (!source) pressedWire = board.FindWireAt(point);
                else if (source.Kind != CardKind.Warehouse)
                {
                    wiringSource = source;
                    clock.RequestSlowMo(true);
                    board.BeginWirePreview(wiringSource);
                }
                return;
            }
            choices.Close();
            if (threatBadge.OverlapPoint(point))
            {
                director.Scout();
                return;
            }
            SortingGroup top = null;
            foreach (var hit in Physics2D.OverlapPointAll(point))
            {
                if (hit.TryGetComponent<MaliceCard>(out _))
                {
                    director.Sortie();
                    return;
                }
                if (hit.TryGetComponent<RaiderAgent>(out _)) continue;
                if (hit.TryGetComponent<CampSurvivorAgent>(out var agent) && agent.Downed) continue;
                if (hit.TryGetComponent<SortingGroup>(out var group) && (!top || group.sortingOrder >= top.sortingOrder))
                    top = group;
            }
            if (!top) return;
            if (top.TryGetComponent<TabletopEntityCard>(out held))
            {
                held.Grab();
                if (!MovingResident) board.Highlight(held.Kind);
                clock.RequestSlowMo(true);
            }
            else if (!top.TryGetComponent(out pack) && !top.TryGetComponent(out resident))
                top.TryGetComponent(out building);
        }

        private void BeginDrag()
        {
            if (pack)
            {
                packOrigin = pack.transform.position;
                packSize = pack.GetComponent<BoxCollider2D>().size;
                lifted = pack.GetComponent<SortingGroup>();
                lifted.sortingOrder = 900;
                return;
            }
            if (building)
            {
                if (!board.TryBeginRelocate(building))
                {
                    building = null;
                    return;
                }
                lifted = building.GetComponent<SortingGroup>();
            }
            else
            {
                if (resident.Downed)
                {
                    resident = null;
                    return;
                }
                resident.Grab();
                lifted = resident.GetComponent<SortingGroup>();
            }
            clock.RequestSlowMo(true);
            ProceduralSfx.Play(Sfx.Pickup);
        }

        private void Release(bool canDrop, Vector3 point)
        {
            if (IsWiring)
            {
                if (canDrop)
                {
                    bool valid = board.TryAddWire(wiringSource, WireTarget(point), out var feedback);
                    HitstopManager.Instance.AddText(point, feedback, valid ? WireLink.ValidColor : WireLink.InvalidColor);
                }
                wiringSource = null;
                board.EndWirePreview();
                clock.RequestSlowMo(false);
                return;
            }
            if (pressedWire != null)
            {
                if (canDrop)
                {
                    board.RemoveWire(pressedWire);
                    board.ShowCut(point, "拆除传送带");
                }
                pressedWire = null;
                return;
            }
            if (pack)
            {
                if (lifted)
                {
                    pack.transform.position = canDrop ? board.ClampToBoard(point, packSize) : packOrigin;
                    lifted.sortingOrder = 420;
                }
                else if (canDrop) pack.Open(bank, board);
                pack = null;
                lifted = null;
                return;
            }
            if (held || lifted)
            {
                board.ClearPreview();
                clock.RequestSlowMo(false);
            }
            if (held)
            {
                if (canDrop && board.TryDeploy(held.Kind, point)) Destroy(held.gameObject);
                else held.ReturnToTable();
            }
            else if (lifted)
            {
                if (building) board.CommitRelocate(building, point, canDrop);
                else DispatchResident(point, canDrop);
            }
            else if (canDrop && building && building.IsDamaged) choices.Open(building, worldCamera);
            else if (canDrop && building && building.Kind == CardKind.Mine) board.ToggleMining(building);
            held = null;
            building = null;
            resident = null;
            lifted = null;
        }

        private void DispatchResident(Vector3 point, bool canDrop)
        {
            var enemy = canDrop ? board.NearestEnemy(point, 1.35f) : null;
            if (!enemy)
            {
                board.Dispatch(resident, point, canDrop);
                return;
            }
            resident.CancelDrag();
            resident.CommandChase(enemy);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && HasPress) Release(false, default);
        }
    }
}
