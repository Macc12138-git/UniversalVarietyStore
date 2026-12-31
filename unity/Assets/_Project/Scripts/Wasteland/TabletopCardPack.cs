using UnityEngine;

namespace UniversalVarietyStore.Wasteland
{
    public sealed class TabletopCardPack : MonoBehaviour
    {
        [SerializeField] private CardJuiceAnimator juice = null;
        [SerializeField] private BoxCollider2D target = null;
        [SerializeField] private TextMesh label = null;
        [SerializeField] private TextMesh seal = null;
        [SerializeField] private TabletopEntityCard cardPrefab = null;

        private bool armoryPack;
        private Vector3 origin;
        private float flight;
        private const float FlightTime = .64f;
        private WastelandResourceBank bank;
        private WastelandGridBoard board;

        private void Start()
        {
            WastelandHudController.BindFont(label);
            WastelandHudController.BindFont(seal);
        }

        public void Drop(int index, Vector3 start)
        {
            armoryPack = index % 2 == 1;
            target.enabled = false;
            // 落点是父节点；使用局部坐标，阴影沿地面移动，卡包本身沿弧线升降。
            origin = transform.parent.InverseTransformPoint(start);
            transform.localPosition = origin;
            flight = FlightTime;
            ProceduralSfx.Play(Sfx.Throw);
        }

        private void Update()
        {
            if (flight <= 0) return;
            flight = Mathf.Max(0, flight - Time.deltaTime);
            float t = 1 - flight / FlightTime;
            float arc = 4 * t * (1 - t);
            transform.localPosition = Vector3.Lerp(origin, Vector3.zero, t);
            juice.HeightZ = origin.y * .22f * arc;
            juice.SpinDegrees = 13 * arc;
            if (flight > 0) return;
            target.enabled = true;
            juice.HappyHop();
            juice.Squash();
            ProceduralSfx.Play(Sfx.Place);
        }

        public void Open(WastelandResourceBank resources, WastelandGridBoard grid)
        {
            target.enabled = false;
            bank = resources;
            board = grid;
            juice.Shake();
            juice.Squash();
            ProceduralSfx.Play(Sfx.Tape);
            Invoke(nameof(Burst), .13f);
        }

        private void Burst()
        {
            ProceduralSfx.Play(Sfx.Throw);
            Eject(CardKind.Mine, -1.5f);
            Eject(armoryPack ? CardKind.Armory : CardKind.Furnace, -.5f);
            Eject(CardKind.Survivor, .5f);
            Eject(CardKind.Scrap, 1.5f);
            Destroy(gameObject);
        }

        private void Eject(CardKind kind, float lane)
        {
            var card = Instantiate(cardPrefab, transform.position, Quaternion.identity, transform.parent);
            card.Launch(kind, lane, bank, board.WarehousePosition);
        }
    }
}
