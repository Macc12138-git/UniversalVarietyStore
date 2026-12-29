using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UniversalVarietyStore
{
    [RequireComponent(typeof(CardJuiceAnimator))]
    public sealed class PlayerController : MonoBehaviour
    {
        public Rect ShopBounds = new Rect(-6, -4, 12, 8);
        [SerializeField, Min(.1f)] private float moveSpeed = 4.8f;
        [SerializeField, Min(1)] private float acceleration = 32;
        [SerializeField, Min(1)] private float braking = 42;
        [SerializeField, Range(1.8f, 2.1f)] private float reach = 1.8f;
        [SerializeField, Min(0)] private float aimTolerance = .45f;
        [SerializeField] private LayerMask interactionLayers = ~0;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Transform holdAnchor = null;
        [SerializeField] private SpriteRenderer bag = null;
        [SerializeField] private WhiteboxArtSetSO artSet = null;
        private readonly List<Collider2D> nearby = new(16);
        [SerializeField] private CardJuiceAnimator juice = null;
        private IInteractable target;
        private IHoldableCard held;
        private IHoldInteractable working;
        private bool waitForRelease;
        private Vector2 velocity;
        private float facing = 1, expressionTime;

        public IHoldableCard HeldItem => Alive(held) ? held : null;
        public IInteractable Target => Alive(target) ? target : null;
        public string Prompt => Target?.GetPrompt(HeldItem) ?? string.Empty;
        public Vector2 MouseWorld { get; private set; }
        public BagExpression Expression { get; private set; }

        private static bool Alive(object value) => value is Object unityObject ? unityObject : value != null;

        public void SetExpression(BagExpression expression, float duration = 0)
        {
            if (HeldItem?.StackCount >= 4)
            {
                expression = BagExpression.Sweating;
                duration = 0;
            }
            Expression = expression;
            expressionTime = duration;
            bag.sprite = artSet ? artSet.PaperBag(expression) : null;
            if (!bag.sprite) bag.sprite = RuntimeSpriteFactory.PaperBag(expression);
            if (expression == BagExpression.Happy) juice.HappyHop();
        }

        internal void StopControls()
        {
            CancelWork();
            Focus(null);
            waitForRelease = true;
            velocity = Vector2.zero;
            juice.SetMovement(0, facing);
        }

        internal void ResetForNight()
        {
            StopControls();
            held = null;
            SetExpression(BagExpression.Normal);
        }

        private void Update()
        {
            if (ShopManager.Instance && ShopManager.Instance.IsModalPhase) return;
            if (Time.timeScale == 0) return;
            if (expressionTime > 0 && (expressionTime -= Time.deltaTime) <= 0)
                SetExpression(BagExpression.Normal);
            Keyboard keyboard = Keyboard.current;
            Move(keyboard);
            Mouse mouse = Mouse.current;
            if (!worldCamera) worldCamera = Camera.main;
            bool aimed = mouse != null && worldCamera && TryAim(mouse.position.ReadValue());
            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(interactionLayers);
            Physics2D.OverlapCircle(transform.position, reach, filter, nearby);
            Focus(FindTarget(out ItemCard chicken));
            if (HandleWork(keyboard)) return;
            if (aimed && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
            {
                if (HeldItem != null)
                {
                    if (mouse.leftButton.wasPressedThisFrame) Throw();
                    else Place();
                    Focus(null);
                    return;
                }
                if (mouse.leftButton.wasPressedThisFrame && chicken)
                    chicken.OnSecondaryInteract(this);
            }
        }

        private bool HandleWork(Keyboard keyboard)
        {
            bool down = keyboard != null && keyboard.fKey.isPressed;
            bool pressed = keyboard != null && keyboard.fKey.wasPressedThisFrame;
            if (!down || pressed) waitForRelease = false;
            var work = Target as IHoldInteractable;
            bool canHold = work != null && work.CanHoldInteract(HeldItem);
            if (!down || !canHold || working != work || pressed) CancelWork();
            if (waitForRelease) return false;
            if (down && canHold)
            {
                working = work;
                if (work.TickHoldInteract(this, Time.deltaTime))
                {
                    working = null;
                    waitForRelease = true;
                }
                return true;
            }
            if (!pressed || canHold || Target == null || !target.CanInteract(HeldItem)) return false;
            target.OnPrimaryInteract(this);
            waitForRelease = down;
            return true;
        }

        private void CancelWork()
        {
            if (Alive(working)) working.CancelHoldInteract();
            working = null;
        }

        private void Move(Keyboard keyboard)
        {
            Vector2 input = keyboard == null ? Vector2.zero : new Vector2(
                keyboard.dKey.ReadValue() - keyboard.aKey.ReadValue(),
                keyboard.wKey.ReadValue() - keyboard.sKey.ReadValue());
            float rate = input == Vector2.zero ? braking : acceleration;
            float speed = moveSpeed * (ShopManager.Instance?.Modifiers.PlayerSpeedMultiplier ?? 1);
            velocity = Vector2.MoveTowards(velocity, input.normalized * speed, rate * Time.deltaTime);
            Vector2 previous = transform.position;
            Vector2 next = Clamp(previous + velocity * Time.deltaTime);
            transform.position = new Vector3(next.x, next.y, transform.position.z);
            if (input.x != 0) facing = Mathf.Sign(input.x);
            juice.SetMovement((next - previous).magnitude / Mathf.Max(.00001f, speed * Time.deltaTime), facing);
            holdAnchor.localPosition = new Vector3(.64f * facing, .35f);
        }

        private Vector2 Clamp(Vector2 point) => new Vector2(
            Mathf.Clamp(point.x, ShopBounds.xMin, ShopBounds.xMax),
            Mathf.Clamp(point.y, ShopBounds.yMin, ShopBounds.yMax));

        private bool TryAim(Vector2 screen)
        {
            Ray ray = worldCamera.ScreenPointToRay(screen);
            var plane = new Plane(Vector3.forward, transform.position);
            if (!plane.Raycast(ray, out float distance)) return false;
            MouseWorld = ray.GetPoint(distance);
            return true;
        }

        private IInteractable FindTarget(out ItemCard chicken)
        {
            chicken = null;
            float chickenScore = float.PositiveInfinity;
            IInteractable best = null;
            float minimum = float.PositiveInfinity;
            foreach (var hit in nearby)
            {
                if (hit.transform.IsChildOf(transform)) continue;
                var candidate = hit.GetComponentInParent<IInteractable>();
                if (candidate == null || candidate is Behaviour behaviour && !behaviour.isActiveAndEnabled) continue;
                Vector2 position = candidate.Transform.position;
                float distance = (position - (Vector2)transform.position).sqrMagnitude;
                if (distance > reach * reach) continue;
                if (!candidate.CanInteract(HeldItem) &&
                    !(candidate is IHoldInteractable work && work.CanHoldInteract(HeldItem))) continue;
                if (candidate is ItemCard card && card.CanSqueak)
                {
                    float aim = (hit.ClosestPoint(MouseWorld) - MouseWorld).sqrMagnitude;
                    float score = aim <= aimTolerance * aimTolerance ? aim : distance + reach * reach;
                    if (score < chickenScore)
                    {
                        chicken = card;
                        chickenScore = score;
                    }
                }
                if (distance >= minimum) continue;
                minimum = distance;
                best = candidate;
            }
            return best;
        }

        private void OnDisable()
        {
            CancelWork();
            Focus(null);
        }

        private void Focus(IInteractable next)
        {
            if (target == next) return;
            Target?.SetHighlighted(false);
            target = next;
            target?.SetHighlighted(true);
        }

        public bool TryPickUp(IHoldableCard card)
        {
            if (HeldItem != null || !Alive(card) || card.IsHeld) return false;
            Focus(null);
            held = card;
            card.OnPickedUp(holdAnchor);
            if (card.StackCount >= 4) SetExpression(BagExpression.Sweating);
            Feedback(card, Sfx.Pickup);
            return true;
        }

        // 设施或顾客接收后接管卡片，不自动把它放回地面。
        public IHoldableCard TakeHeldItem()
        {
            var card = HeldItem;
            if (card == null) return null;
            held = null;
            if (card.StackCount >= 4) SetExpression(BagExpression.Normal);
            Feedback(card, Sfx.Place);
            return card;
        }

        private void Place()
        {
            Vector2 origin = transform.position;
            Vector2 offset = MouseWorld - origin;
            Vector2 direction = offset == Vector2.zero ? Vector2.right * facing : offset.normalized;
            float distance = Mathf.Clamp(offset.magnitude, 1.05f, reach);
            for (int index = 0; index < 16; index++)
            {
                int step = index % 2 == 0 ? index / 2 : -(index + 1) / 2;
                Vector2 point = Clamp(origin + (Vector2)(Quaternion.Euler(0, 0, step * 22.5f) * direction) * distance);
                if ((point - origin).sqrMagnitude < 1f) continue;
                var filter = new ContactFilter2D { useTriggers = true };
                filter.SetLayerMask(interactionLayers);
                if (Physics2D.OverlapCircle(point, .31f, filter, nearby) != 0) continue;
                TakeHeldItem().OnPlacedAt(point);
                return;
            }
        }

        private void Throw()
        {
            var card = held;
            held = null;
            Vector2 origin = transform.position;
            Vector2 direction = (MouseWorld - origin).normalized;
            if (direction == Vector2.zero) direction = Vector2.right * facing;
            Feedback(card, Sfx.Throw);
            card.OnThrown(origin, direction * 8, .35f, 4.2f);
            if (card.StackCount >= 4) SetExpression(BagExpression.Normal);
            else SetExpression(BagExpression.Sweating, .45f);
        }

        private void Feedback(IHoldableCard card, Sfx sound)
        {
            juice.Squash();
            if (card.Transform.TryGetComponent(out CardJuiceAnimator animator)) animator.Squash();
            ProceduralSfx.Play(sound);
        }
    }
}
