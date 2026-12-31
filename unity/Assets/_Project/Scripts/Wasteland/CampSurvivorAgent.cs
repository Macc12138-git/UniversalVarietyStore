using UnityEngine;
using UnityEngine.Rendering;

namespace UniversalVarietyStore.Wasteland
{
    // 文字在摇摆翻面之后校正方向，卡面和阴影仍由公共动画组件驱动。
    [DefaultExecutionOrder(150)]
    public sealed class CampSurvivorAgent : MonoBehaviour
    {
        public const float Width = 1.05f;
        public const float Height = 1.25f;
        private enum Activity { Wandering, WorkingInWorkshop, MovingToMine, Mining, Rally, Chase, Downed }

        [SerializeField] private CardJuiceAnimator juice = null;
        [SerializeField] private TextMesh label = null;
        [SerializeField] private TextMesh status = null;
        [SerializeField] private SortingGroup sorting = null;
        [SerializeField] private float walkSpeed = 1.65f;
        [SerializeField] private float runSpeed = 3.9f;
        [SerializeField] private float miningInterval = 2f;
        [SerializeField] private CardHealthView health = null;
        [SerializeField] private GameObject armedBadge = null;
        private GridEntity lastPostSite;
        private RaiderAgent enemy;
        private float attackDelay;
        public bool Armed { get; private set; }
        public int MaxHp => Armed ? 180 : 100;
        public int Hp { get; private set; } = 100;
        public bool Downed => activity == Activity.Downed;
        private bool Fighting => activity is Activity.Chase or Activity.Rally;

        private WastelandGridBoard board;
        private float workDuration;
        private GridEntity site;
        private Activity activity;
        private float remaining;
        private bool dragging;
        private Vector3 dragOrigin;

        internal Vector3 Destination { get; private set; }
        internal bool Available => activity is Activity.Wandering or Activity.WorkingInWorkshop;
        internal bool IsBoosting(GridEntity site) =>
            !dragging && site == this.site && transform.position == site.WorkPadPosition;

        internal void Settle(WastelandGridBoard camp, Vector3 position)
        {
            board = camp;
            WastelandHudController.BindFont(label);
            WastelandHudController.BindFont(status);
            transform.position = position;
            juice.HappyHop();
            Wander();
        }

        internal void LeaveSite(GridEntity target)
        {
            if (site == target) Wander();
        }

        private void LeavePost()
        {
            if (site && site.Kind == CardKind.Mine) site.SetMiner(null);
            site = null;
        }

        internal void Wander()
        {
            LeavePost();
            lastPostSite = null;
            enemy = null;
            activity = Activity.Wandering;
            status.text = "闲逛";
            Destination = board.RoamPoint(this);
            remaining = 0;
        }

        internal void Assign(GridEntity target)
        {
            LeavePost();
            lastPostSite = null;
            enemy = null;
            site = target;
            if (site.Kind == CardKind.Mine)
            {
                if (site.Miner) site.Miner.Wander();
                site.SetMiner(this);
            }
            Approach();
        }

        internal void OnRelocated(GridEntity entity)
        {
            if (site == entity) Approach();
        }

        private void Approach()
        {
            Destination = board.WorkPoint(site, this);
            activity = site.IsWorkshop ? Activity.WorkingInWorkshop : Activity.MovingToMine;
            status.text = site.IsWorkshop ? "前往作坊" : "前往矿脉";
            remaining = 0;
        }

        private void Mobilize()
        {
            if (Fighting) return;
            lastPostSite = site;
            LeavePost();
            attackDelay = 0;
        }

        public void RecallAndSortie(Vector3 rallyPoint, WastelandResourceBank bank)
        {
            if (Downed) return;
            Mobilize();
            if (!Armed && bank.TryConsumeGear(1))
            {
                Armed = true;
                Hp += 80;
                label.text = "⚔武装";
                armedBadge.SetActive(true);
            }
            activity = Activity.Rally;
            status.text = "集结";
            Destination = rallyPoint;
        }

        public void CommandChase(RaiderAgent target)
        {
            if (Downed) return;
            Mobilize();
            enemy = target;
            activity = Activity.Chase;
            status.text = "追击";
        }

        internal bool Engaging(RaiderAgent target) =>
            !dragging && activity == Activity.Chase && enemy == target &&
            Vector3.Distance(transform.position, target.transform.position) <= RaiderAgent.Reach;

        internal void TakeDamage(int damage)
        {
            Hp = Mathf.Max(0, Hp - damage);
            health.Flash();
            juice.Shake();
            if (Hp > 0) return;
            activity = Activity.Downed;
            status.text = "重伤 · 救治中";
            status.characterSize = .14f * 10 / status.fontSize;
            juice.SpinDegrees = -15;
            juice.SetMovement(0, 0);
            remaining = 4.5f;
        }

        public void ReturnAfterBattle()
        {
            if (!Fighting) return;
            ResumePost();
        }

        private void ResumePost()
        {
            if (lastPostSite && !lastPostSite.IsDamaged && !lastPostSite.Miner)
                Assign(lastPostSite);
            else Wander();
        }

        private void Recover(float dt)
        {
            remaining -= dt;
            if (remaining > 0) return;
            Hp = MaxHp / 2;
            juice.SpinDegrees = 0;
            juice.HappyHop();
            status.characterSize = .185f * 10 / status.fontSize;
            ResumePost();
        }

        internal void Grab()
        {
            dragging = true;
            dragOrigin = transform.position;
            juice.SetMovement(0, 0);
            juice.UseUnscaledTime = true;
            juice.SetHighlighted(true);
            juice.HeightZ = .42f;
        }

        internal void CancelDrag() => Drop(dragOrigin);

        internal void Drop(Vector3 position)
        {
            transform.position = position;
            dragging = false;
            juice.HeightZ = 0;
            juice.UseUnscaledTime = false;
            juice.SetHighlighted(false);
            juice.Squash();
        }

        private void Fight(float dt)
        {
            if (activity == Activity.Rally && transform.position != Destination)
            {
                Move(runSpeed, dt);
                return;
            }
            if (activity == Activity.Rally || !enemy || enemy.Hp == 0)
                CommandChase(board.NearestEnemy(transform.position));
            attackDelay -= dt;
            if (!Engaging(enemy))
            {
                Destination = enemy.transform.position;
                Move(runSpeed, dt);
                return;
            }
            juice.SetMovement(0, 0);
            if (attackDelay > 0 || enemy.Airborne) return;
            status.text = "交战";
            juice.Squash();
            attackDelay = .65f;
            enemy.TakeDamage(Armed ? 32 : 14);
        }

        private void Move(float speed, float dt)
        {
            juice.SetMovement(speed / runSpeed, Destination.x - transform.position.x);
            transform.position = Vector3.MoveTowards(transform.position, Destination, speed * dt);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dragging) return;
            if (Downed) { Recover(dt); return; }
            if (Fighting)
            {
                if (dt > 0) Fight(dt);
                return;
            }
            if (site && !site.IsPlaced)
            {
                juice.SetMovement(0, 0);
                return;
            }
            if (transform.position != Destination)
            {
                float speed = activity == Activity.MovingToMine ? runSpeed : walkSpeed;
                Move(speed, dt);
                return;
            }
            juice.SetMovement(0, 0);
            if (remaining == 0 && dt > 0) Arrive();
            remaining -= dt;
            if (activity == Activity.Mining && (dt > 0 || remaining > 0))
                site.ReportProgress(Mathf.Clamp01(1 - remaining / workDuration));
            if (dt > 0 && remaining <= 0) FinishActivity();
        }

        private void Arrive()
        {
            switch (activity)
            {
                case Activity.Wandering:
                    if (Random.value < .45f) juice.HappyHop();
                    remaining = Random.Range(.65f, 1.5f);
                    break;
                case Activity.WorkingInWorkshop:
                    status.text = "作坊作业";
                    juice.Squash();
                    remaining = Random.Range(4f, 7f);
                    break;
                case Activity.MovingToMine:
                    activity = Activity.Mining;
                    status.text = "采矿中";
                    workDuration = miningInterval;
                    remaining = workDuration;
                    break;
            }
        }

        private void FinishActivity()
        {
            if (activity == Activity.Mining)
            {
                juice.Squash();
                juice.Shake();
                site.Strike();
                board.LaunchProduct(site, site.Product);
                remaining += miningInterval;
                return;
            }
            var workshop = activity == Activity.Wandering ? board.NearestWorkshop(transform.position) : null;
            if (workshop) Assign(workshop);
            else Wander();
        }

        private void LateUpdate()
        {
            health.Show(Hp, MaxHp, Fighting);
            sorting.sortingOrder = dragging ? 900 : 200 - Mathf.RoundToInt(transform.position.y * 20);
            bool onPad = site && IsBoosting(site);
            transform.localScale = onPad ? Vector3.one * .54f : Vector3.one;
            float sign = Mathf.Sign(label.transform.parent.localScale.x);
            label.transform.localScale = status.transform.localScale = new Vector3(sign, 1, 1);
        }
    }
}
