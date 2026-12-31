using UnityEngine;
using UnityEngine.Rendering;

namespace UniversalVarietyStore.Wasteland
{
    public sealed class TabletopEntityCard : MonoBehaviour
    {
        private enum Motion { Eject, Bounce, ToWarehouse, FlyingPayload, Idle, Held, Returning }

        [SerializeField] private CardJuiceAnimator juice = null;
        [SerializeField] private WastelandArtSetSO art = null;
        [SerializeField] private SpriteRenderer header = null;
        [SerializeField] private SpriteRenderer icon = null;
        [SerializeField] private TextMesh label = null;
        [SerializeField] private SortingGroup sorting = null;
        [SerializeField] private BoxCollider2D target = null;

        private WastelandResourceBank bank;
        private PayloadKind payload;
        private int amount = 1;
        private GridEntity targetSite;
        private Motion motion;
        private Vector3 warehouse;
        private Vector3 home;
        private Vector3 from;
        private Vector3 to;
        private float elapsed;
        private float duration;
        private float peak;
        private float spin;
        private float tiltVelocity;
        public CardKind Kind { get; private set; }

        public void Launch(CardKind kind, float lane, WastelandResourceBank resources, Vector3 destination)
        {
            Kind = kind;
            bank = resources;
            warehouse = destination;
            (label.text, icon.sprite, header.color) = art.Appearance(kind);
            if (kind is CardKind.Furnace or CardKind.Armory) label.text += "蓝图";
            WastelandHudController.BindFont(label);
            bool scrap = kind == CardKind.Scrap;
            sorting.sortingOrder = scrap ? 500 : 400;

            // 以中心反应炉为桌面原点，整体平移扇面，避免边缘几张卡重叠。
            float spacing = target.size.x + .22f;
            float halfSpan = 1.5f * spacing + target.size.x * .5f;
            float limitX = WastelandGridBoard.Width * .5f - halfSpan;
            float limitY = (WastelandGridBoard.Height - target.size.y) * .5f;
            float center = Mathf.Clamp(transform.position.x, warehouse.x - limitX, warehouse.x + limitX);
            float rise = .46f - .32f * lane * lane;
            home = new Vector3(center + lane * spacing,
                Mathf.Clamp(transform.position.y + rise, warehouse.y - limitY, warehouse.y + limitY), 0);
            spin = -lane * 13;
            Vector3 contact = Vector3.Lerp(transform.position, home, .83f);
            Arc(Motion.Eject, contact, .38f + .035f * lane, scrap ? 1.28f : .95f);
        }

        internal void LaunchPayload(PayloadKind payload, WastelandResourceBank resources,
            GridEntity targetSite, Vector3 fallbackWarehouse, int amount = 1)
        {
            this.amount = amount;
            this.payload = payload;
            this.targetSite = targetSite;
            bank = resources;
            warehouse = fallbackWarehouse;
            (gameObject.name, icon.sprite, header.color) = art.Appearance(payload);
            sorting.sortingOrder = 600;
            transform.localScale = Vector3.one * .42f;
            bool loot = payload == PayloadKind.MonsterMaterial;
            label.gameObject.SetActive(loot);
            if (loot)
            {
                label.text = gameObject.name;
                WastelandHudController.BindFont(label);
                transform.localScale = Vector3.one * .65f;
            }
            icon.transform.localPosition = Vector3.down * .10f;
            icon.transform.localScale = Vector3.one * .68f;
            juice.SetHighlighted(true);
            spin = 28;
            Arc(Motion.FlyingPayload, warehouse, .66f, 1.75f / transform.localScale.y);
        }

        private void Arc(Motion next, Vector3 end, float seconds, float height)
        {
            motion = next;
            from = transform.position;
            to = end;
            duration = seconds;
            elapsed = 0;
            peak = height;
        }

        private void Update()
        {
            if (motion is Motion.Idle or Motion.Held) return;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float arc = 4 * t * (1 - t);
            if (motion == Motion.FlyingPayload) to = targetSite ? targetSite.transform.position : warehouse;
            transform.position = Vector3.Lerp(from, to, motion == Motion.ToWarehouse ? t * t : t);
            juice.HeightZ = peak * arc;
            juice.SpinDegrees = spin * arc;
            if (t < 1) return;

            juice.Squash();
            switch (motion)
            {
                case Motion.Eject:
                    ProceduralSfx.Play(Sfx.Bounce, .45f);
                    spin *= -.25f;
                    Arc(Motion.Bounce, home, .16f, .22f);
                    break;
                case Motion.Bounce when Kind == CardKind.Scrap:
                    payload = PayloadKind.Scrap;
                    ProceduralSfx.Play(Sfx.Throw, .6f);
                    Arc(Motion.ToWarehouse, warehouse, .55f, 1.18f);
                    break;
                case Motion.ToWarehouse:
                case Motion.FlyingPayload:
                    bank.Deliver(payload, targetSite, amount);
                    Destroy(gameObject);
                    break;
                default:
                    motion = Motion.Idle;
                    target.enabled = true;
                    break;
            }
        }

        public void Grab()
        {
            motion = Motion.Held;
            target.enabled = false;
            sorting.sortingOrder = 900;
            juice.UseUnscaledTime = true;
            juice.SetHighlighted(true);
            juice.Squash();
            juice.HeightZ = .42f;
            tiltVelocity = 0;
            ProceduralSfx.Play(Sfx.Pickup);
        }

        public void Follow(Vector3 point)
        {
            float dt = Time.unscaledDeltaTime;
            float lean = Mathf.Clamp((transform.position.x - point.x) * 40, -16, 16);
            juice.SpinDegrees = Mathf.SmoothDamp(juice.SpinDegrees, lean, ref tiltVelocity, .07f, Mathf.Infinity, dt);
            transform.position = point;
        }

        public void ReturnToTable()
        {
            juice.UseUnscaledTime = false;
            juice.SetHighlighted(false);
            sorting.sortingOrder = 400;
            transform.position += Vector3.up * juice.HeightZ;
            juice.HeightZ = 0;
            spin = -10;
            Arc(Motion.Returning, home, .32f, .65f);
            ProceduralSfx.Play(Sfx.Throw, .6f);
        }
    }
}
