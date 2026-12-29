using System.Collections.Generic;
using UnityEngine;

namespace UniversalVarietyStore
{
    public sealed class ItemCard : MonoBehaviour, IHoldableCard, IInteractable
    {
        private sealed class Layer
        {
            public ItemDataSO Data;
            public ItemTag Tags;
            public bool Sparked;
            public string Name => Sparked ? "火花怪电池" : Data.displayName;
        }

        private readonly List<Layer> layers = new();
        private readonly List<ItemDataSO> sources = new();
        private readonly List<RaycastHit2D> hits = new();
        private readonly HashSet<Collider2D> reported = new();
        [SerializeField] private CardJuiceAnimator juice = null;
        [SerializeField] private CircleCollider2D pickup = null;
        [SerializeField] private SpriteRenderer shadow = null, glow = null;
        [SerializeField] private WhiteboxArtSetSO artSet = null;
        private ItemCard prefabSource;
        [SerializeField] private Transform tower = null;
        private Vector2 velocity;
        private float verticalSpeed;
        private int landings;
        private bool soundsOnLand, bounced, droppingReward;

        public static event System.Action<ItemCard, Collider2D> ThrownHit;
        public Transform Transform => transform;
        public string DisplayName { get; private set; }
        public ItemTag CurrentTags { get; private set; }
        public int StackCount => layers.Count;
        public bool IsCombined => StackCount > 1;
        public int BasePrice { get; private set; }
        public IReadOnlyList<ItemDataSO> SourceItems { get; private set; }
        public bool IsFlying { get; private set; }
        public bool IsHeld { get; private set; }
        public bool CanSqueak => isActiveAndEnabled && CanInteract(null) && CurrentTags.HasAny(ItemTag.Loud);
        public Rect ShopBounds { get; set; }
        internal bool ExplodesInMicrowave { get; private set; }
        internal bool HasSparked { get; private set; }

        public static ItemCard SpawnMysteryReward(ItemCard prefab, ItemDataSO[] stockPool, Vector2 pos, Rect bounds)
        {
            if (!prefab || stockPool == null || stockPool.Length == 0) return null;
            ItemDataSO Pick() => stockPool[Random.Range(0, stockPool.Length)];
            var data = Pick();
            var layer = new Layer { Data = data, Tags = data.baseTags };
            switch (Random.Range(0, 3))
            {
                case 0:
                    layer.Tags = layer.Tags.Heated();
                    break;
                case 1:
                    layer.Tags |= ItemTag.Weird | (Random.value < .5f ? ItemTag.Bright : ItemTag.Burnt);
                    break;
                default:
                    var tower = SpawnLayer(prefab, layer, pos, bounds);
                    tower.Combine(Spawn(prefab, Pick(), pos, bounds));
                    return tower;
            }
            return SpawnLayer(prefab, layer, pos, bounds);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetHits() => ThrownHit = null;

        public static ItemCard Spawn(ItemCard prefab, ItemDataSO data, Vector2 position, Rect bounds)
        {
            if (!data) throw new System.ArgumentNullException(nameof(data));
            return SpawnLayer(prefab, new Layer { Data = data, Tags = data.baseTags }, position, bounds);
        }

        private static ItemCard SpawnLayer(ItemCard prefab, Layer layer, Vector2 position, Rect bounds)
        {
            var card = Instantiate(prefab, position, Quaternion.identity);
            card.prefabSource = prefab;
            card.ShopBounds = bounds;
            card.layers.Add(layer);
            card.SourceItems = card.sources.AsReadOnly();
            card.Refresh();
            card.OnPlacedAt(position);
            return card;
        }

        private static SpriteRenderer LayerSprite(Transform parent, string label, Sprite sprite, int order, float size)
        {
            var renderer = new GameObject(label, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.transform.localScale = Vector3.one * size;
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        private void Refresh()
        {
            sources.Clear();
            CurrentTags = ItemTag.None;
            BasePrice = 0;
            soundsOnLand = ExplodesInMicrowave = HasSparked = false;
            foreach (Transform child in tower)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            foreach (var layer in layers)
            {
                sources.Add(layer.Data);
                HasSparked |= layer.Sparked;
                CurrentTags |= layer.Tags;
                BasePrice += layer.Data.basePrice;
                soundsOnLand |= layer.Data.triggersSoundOnLand;
                ExplodesInMicrowave |= layer.Data.explodesInMicrowave && !layer.Sparked;
            }
            DisplayName = StackCount switch
            {
                1 => layers[0].Name,
                2 => $"{layers[0].Name}+{layers[1].Name}",
                _ => $"{StackCount}层胶带塔"
            };
            name = DisplayName;
            glow.enabled = CurrentTags.HasAny(ItemTag.Bright);
            tower.localRotation = Quaternion.identity;
            for (int index = 0; index < StackCount; index++)
            {
                int side = index % 2 == 0 ? 1 : -1;
                int order = 20 + index * 3;
                Color fill = CurrentTags.HasAny(ItemTag.Burnt) ? new Color(.17f, .12f, .13f) : sources[index].cardColor;
                var sprite = artSet && artSet.card ? artSet.card : RuntimeSpriteFactory.Card;
                var face = LayerSprite(tower, "Layer", sprite, order, .6f).transform;
                LayerSprite(face, "Fill", sprite, order + 1, .91f).color = fill;
                if (index == 0) continue;
                face.localPosition = new Vector3(side * .09f, index * .26f);
                face.localRotation = Quaternion.Euler(0, 0, side * 9);
                var tape = LayerSprite(face, "Tape", artSet && artSet.tape ? artSet.tape : RuntimeSpriteFactory.Tape, order + 2, .83f).transform;
                tape.localPosition = new Vector3(-side * .1f, -.39f);
                tape.localRotation = Quaternion.Euler(0, 0, -side * 29);
            }
        }

        internal void Combine(ItemCard top)
        {
            layers.AddRange(top.layers);
            top.gameObject.SetActive(false);
            Destroy(top.gameObject);
            Refresh();
            juice.Squash();
        }

        internal void Heat(bool burnt, bool shortCircuit = false)
        {
            foreach (var layer in layers)
            {
                layer.Tags = layer.Tags.Heated();
                if (burnt) layer.Tags |= ItemTag.Burnt;
                if (!shortCircuit || !layer.Data.explodesInMicrowave) continue;
                layer.Sparked = true;
                layer.Tags |= ItemTag.Bright;
            }
            Refresh();
            juice.Shake();
        }

        public bool CanInteract(IHoldableCard heldItem) => pickup.enabled && !IsFlying && !IsHeld && heldItem == null;
        public string GetPrompt(IHoldableCard heldItem) => CanInteract(heldItem)
            ? $"[F] 拾取{DisplayName}" + (CanSqueak ? " [左键] 捏响" : string.Empty) : string.Empty;
        public void SetHighlighted(bool highlighted) => juice.SetHighlighted(highlighted && pickup.enabled);
        public void OnPrimaryInteract(PlayerController player)
        {
            if (CanInteract(player.HeldItem)) player.TryPickUp(this);
        }
        public void OnSecondaryInteract(PlayerController player)
        {
            if (player.HeldItem == null && CanSqueak) TriggerSecondaryAction();
        }
        public void TriggerSecondaryAction()
        {
            if (CurrentTags.HasAny(ItemTag.Loud)) Squeak();
        }
        private void Squeak()
        {
            juice.Squash();
            ProceduralSfx.Play(Sfx.Chicken);
            HitstopManager.Instance?.EmitSoundWave(transform.position, 3f);
            HitstopManager.Instance?.Shake();
            HitstopManager.Instance?.AddText(transform.position, "啊——！", Color.yellow);
        }

        internal void Dock(Transform parent, Vector2 offset)
        {
            IsHeld = IsFlying = false;
            pickup.enabled = shadow.enabled = false;
            juice.HeightZ = juice.SpinDegrees = 0;
            SetHighlighted(false);
            transform.SetParent(parent, false);
            transform.localPosition = offset;
        }

        public void OnPickedUp(Transform holdAnchor)
        {
            Dock(holdAnchor, Vector2.zero);
            IsHeld = true;
        }

        private Vector2 Clamp(Vector2 point) => new Vector2(
            Mathf.Clamp(point.x, ShopBounds.xMin, ShopBounds.xMax),
            Mathf.Clamp(point.y, ShopBounds.yMin, ShopBounds.yMax));

        public void OnPlacedAt(Vector2 worldPos)
        {
            Dock(null, Clamp(worldPos));
            pickup.enabled = shadow.enabled = true;
        }

        internal void DropBesideBox(Vector2 origin)
        {
            OnThrown(origin, Vector2.down * 1.5f, .4f, 2.3f);
            droppingReward = true;
        }

        public void OnThrown(Vector2 origin, Vector2 velocity, float initialHeightZ, float initialVerticalVelocity)
        {
            droppingReward = false;
            Dock(null, Clamp(origin));
            IsFlying = shadow.enabled = true;
            this.velocity = velocity;
            juice.HeightZ = initialHeightZ;
            verticalSpeed = initialVerticalVelocity;
            landings = 0;
            reported.Clear();
        }

        public void BounceOff(Vector2 awayDir)
        {
            if (!IsFlying) return;
            velocity = (awayDir == Vector2.zero ? Vector2.up : awayDir.normalized) * 3.6f;
            verticalSpeed = 2.5f;
            bounced = true;
            juice.Shake();
        }

        private void Update()
        {
            if (StackCount >= 4)
            {
                float angle = Mathf.Sin(Time.time * 7) * (StackCount - 2) * (IsHeld ? 3 : 1);
                tower.localRotation = Quaternion.Euler(0, 0, angle);
            }
            float remaining = Time.deltaTime;
            while (IsFlying && remaining > 0 && isActiveAndEnabled)
            {
                float step = Mathf.Min(.016f, remaining);
                remaining -= step;
                Fly(step);
            }
        }

        private void Fly(float step)
        {
            Vector2 start = transform.position;
            Vector2 next = start + velocity * step;
            Vector2 end = Clamp(next);
            if (!droppingReward && Intercept(start, end - start)) return;
            transform.position = end;
            if (next != end) Reflect(next, end);
            juice.SpinDegrees += step * 620;
            verticalSpeed -= 15 * step;
            juice.HeightZ += verticalSpeed * step;
            if (juice.HeightZ > 0) return;
            juice.HeightZ = 0;
            ProceduralSfx.Play(Sfx.Bounce, 1f / (landings + 1));
            juice.Squash();
            if (landings == 0 && (soundsOnLand || CurrentTags.HasAny(ItemTag.Loud))) Squeak();
            if (++landings >= 3) OnPlacedAt(end);
            else
            {
                verticalSpeed *= -.48f;
                velocity *= .55f;
            }
        }

        private bool Intercept(Vector2 start, Vector2 motion)
        {
            Physics2D.CircleCast(start, .18f, motion.normalized, new ContactFilter2D { useTriggers = true }, hits, motion.magnitude);
            bounced = false;
            foreach (var hit in hits)
            {
                var target = hit.collider;
                if (!target || target.GetComponentInParent<PlayerController>()) continue;
                var oven = target.GetComponentInParent<MicrowaveStation>();
                if (oven && oven.TryAcceptThrownItem(this)) return true;
                var table = target.GetComponentInParent<TapeTableStation>();
                if (table && table.TryAcceptThrownItem(this)) return true;
                if (oven || table || target.GetComponentInParent<ShelfStation>() || !reported.Add(target)) continue;
                transform.position = start + motion * hit.fraction;
                ThrownHit?.Invoke(this, target);
                if (!this || !isActiveAndEnabled || !IsFlying || bounced) return true;
            }
            return false;
        }

        private void Reflect(Vector2 next, Vector2 end)
        {
            float impact = 0;
            if (next.x != end.x)
            {
                impact = Mathf.Abs(velocity.x);
                velocity.x *= -.72f;
            }
            if (next.y != end.y)
            {
                impact = Mathf.Max(impact, Mathf.Abs(velocity.y));
                velocity.y *= -.72f;
            }
            juice.Shake();
            if (StackCount < 4 || impact < 6 || ShopManager.Instance?.Modifiers.PreventTowerDrop == true || Random.value >= .4f) return;
            var top = layers[StackCount - 1];
            layers.RemoveAt(StackCount - 1);
            Refresh();
            Vector2 inward = (end - next).normalized;
            var loose = SpawnLayer(prefabSource, top, end, ShopBounds);
            loose.OnThrown(end, inward * 3 + Vector2.Perpendicular(inward), 1, 2.2f);
            HitstopManager.Instance?.AddText(end, "塔顶先下班了！", Color.yellow);
        }
    }
}
