using UnityEngine;
using UnityEngine.Rendering;

namespace UniversalVarietyStore.Wasteland
{
    [DefaultExecutionOrder(140)]
    public sealed class RaiderAgent : MonoBehaviour
    {
        internal const float Reach = 1.08f;
        private const int MaxHp = 60;
        private const float DropTime = .6f;
        [SerializeField] private TextMesh label = null;
        [SerializeField] private TextMesh status = null;
        [SerializeField] private CardJuiceAnimator juice = null;
        [SerializeField] private CardHealthView health = null;
        [SerializeField] private SortingGroup sorting = null;
        [SerializeField] private float speed = 1.85f;
        [SerializeField] private int meleeDamage = 12;

        private WastelandGridBoard board;
        private float drop;
        private Vector3 origin;
        private Vector3 landing;
        private float attackTime;
        private bool intercepted;

        public int Hp { get; private set; } = MaxHp;
        internal GridEntity TargetSite { get; private set; }
        internal bool Airborne => drop > 0;

        internal void Spawn(WastelandGridBoard camp, Vector3 point, GridEntity target)
        {
            board = camp;
            TargetSite = target;
            intercepted = !target;
            origin = transform.position;
            landing = point;
            drop = DropTime;
            board.RegisterRaider(this);
            WastelandHudController.BindFont(label);
            WastelandHudController.BindFont(status);
            health.Show(Hp, MaxHp, true);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            if (Airborne)
            {
                drop = Mathf.Max(0, drop - dt);
                float t = 1 - drop / DropTime;
                transform.position = Vector3.Lerp(origin, landing, t);
                juice.HeightZ = 5 * t * (1 - t);
                if (!Airborne) juice.Squash();
                return;
            }
            foreach (var resident in board.Residents)
            {
                if (!resident.Engaging(this)) continue;
                Attack(resident, dt);
                return;
            }
            if (intercepted) return;
            Raid(dt);
        }

        private void Raid(float dt)
        {
            if (!TargetSite || TargetSite.IsDamaged || !TargetSite.IsPlaced)
                TargetSite = board.PriorityTarget(true);
            Vector3 point = TargetSite.Kind == CardKind.Warehouse
                ? TargetSite.transform.position + Vector3.down : TargetSite.WorkPadPosition;
            if (transform.position == point)
            {
                Attack(null, dt);
                return;
            }
            attackTime = 0;
            if (status.text != "袭扰") status.text = "袭扰";
            juice.SetMovement(1, point.x - transform.position.x);
            transform.position = Vector3.MoveTowards(transform.position, point, speed * dt);
        }

        private void Attack(CampSurvivorAgent opponent, float dt)
        {
            juice.SetMovement(0, 0);
            string action = opponent ? "交战" : "破坏中";
            if (status.text != action) status.text = action;
            attackTime += dt;
            if (attackTime < 1) return;
            attackTime -= 1;
            juice.Squash();
            if (opponent) opponent.TakeDamage(meleeDamage);
            else TargetSite.TakeDamage(22);
            ProceduralSfx.Play(Sfx.Impact, .45f);
        }

        internal void TakeDamage(int damage)
        {
            Hp = Mathf.Max(0, Hp - damage);
            health.Show(Hp, MaxHp, true);
            health.Flash();
            juice.Shake();
            if (Hp > 0) return;
            enabled = false;
            GetComponent<CardBurst>().Burst();
            board.Defeat(this);
        }

        private void LateUpdate()
        {
            sorting.sortingOrder = Airborne ? 650 : 205 - Mathf.RoundToInt(transform.position.y * 20);
            float sign = Mathf.Sign(label.transform.parent.localScale.x);
            label.transform.localScale = status.transform.localScale = new Vector3(sign, 1, 1);
        }
    }
}
