using System.Collections.Generic;
using UnityEngine;

namespace UniversalVarietyStore
{
    [DefaultExecutionOrder(100)]
    public sealed class WhiteboxOverlayUI : MonoBehaviour
    {
        private const string Controls = "WASD移动 | F交互/拿取(胶带台长按F) | 左键投掷/捏鸡 | 右键轻放 | Tab停电夜 | R重置波次";
        private static readonly Color Ink = new(.055f, .044f, .12f, .93f);
        private static readonly Color Mint = new(.43f, 1, .84f);
        private static readonly Color Gold = new(1, .83f, .4f);
        private readonly List<GameObject> roots = new(48);
        private readonly List<ItemCard> loose = new(16);
        private readonly Dictionary<ItemTag, string> tags = new();
        private readonly GUIContent content = new();
        [SerializeField] private ShopManager shop = null;
        [SerializeField] private ShelfStation[] shelves = null;
        [SerializeField] private MicrowaveStation oven = null;
        [SerializeField] private TapeTableStation table = null;
        private Camera world;
        private Font font;
        private GUIStyle label;
        private GUIStyleState normal;
        private Texture2D pixel;
        private string status, progress, slots, prompt;
        private float line;

        private void Awake()
        {
            world = Camera.main;
            font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "PingFang SC", "Hiragino Sans GB", "Noto Sans CJK SC", "SimHei", "Arial" }, 16);
            label = new GUIStyle { font = font, alignment = TextAnchor.MiddleCenter, richText = true };
            normal = label.normal;
            pixel = Texture2D.whiteTexture;
        }

        private void OnDestroy()
        {
            if (font) Destroy(font);
        }

        private void LateUpdate()
        {
            int size = Mathf.Clamp(Mathf.RoundToInt(Screen.height / 58f), 12, 24);
            if (label.fontSize != size) label.fontSize = size;
            line = size + 7;
            string night = shop.IsBlackout ? "暴雨停电夜" : "霓虹夜";
            status = $"《巷口25点便利店 M1白盒》  ｜  营业额 {shop.Money}元  ｜  接待 {shop.ServedCount}/{shop.WaveTarget}  ｜  {night}";
            if (shop.ServedCount == shop.WaveTarget) status += "  ·  本波完成！";
            progress = "老式微波炉 · " + oven.StatusLabel;
            slots = table.IsHoldInteracting ? "缠胶带中..." : $"黄胶带台  {table.SlotCount}/2" + (table.IsFull ? "  可打包" : "");
            prompt = shop.Player.Prompt;
            loose.Clear();
            gameObject.scene.GetRootGameObjects(roots);
            foreach (var root in roots)
                if (root.activeInHierarchy && root.TryGetComponent(out ItemCard card) && !card.IsFlying)
                    loose.Add(card);
            if (shop.Player.HeldItem is ItemCard held) loose.Add(held);
            foreach (var card in loose)
                if (!tags.ContainsKey(card.CurrentTags)) tags.Add(card.CurrentTags, ColoredTags(card.CurrentTags));
        }

        private static string ColoredTags(ItemTag flags)
        {
            string result = "";
            for (int bit = 1; bit <= (int)ItemTag.Burnt; bit <<= 1)
            {
                var tag = (ItemTag)bit;
                if (!flags.HasAny(tag)) continue;
                Color tint = tag == ItemTag.Burnt ? new Color(1, .59f, .33f) : tag.TagColor();
                result += $"<color=#{ColorUtility.ToHtmlStringRGB(tint)}>{tag.Label()}</color>";
            }
            return result;
        }

        private Vector2 ScreenPoint(Vector3 position)
        {
            Vector3 point = world.WorldToScreenPoint(position);
            return new Vector2(point.x, Screen.height - point.y);
        }

        private void Fill(Rect area, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(area, pixel);
            GUI.color = Color.white;
        }

        private void Caption(Vector2 center, string text, Color tint, bool backdrop = true)
        {
            if (string.IsNullOrEmpty(text)) return;
            content.text = text;
            float width = Mathf.Min(Screen.width, Mathf.Ceil(label.CalcSize(content).x) + 12);
            var area = new Rect(Mathf.Clamp(center.x - width / 2, 0, Screen.width - width),
                Mathf.Clamp(center.y - line / 2, 0, Screen.height - line), width, line);
            if (backdrop) Fill(area, Ink);
            normal.textColor = tint;
            GUI.Label(area, content, label);
        }

        private void ProgressBar(Vector2 center, float fraction, Color tint)
        {
            var track = new Rect(center.x - line * 3, center.y + line / 2, line * 6, 6);
            Fill(track, Ink);
            track.width *= fraction;
            Fill(track, tint);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !world || line == 0) return;
            Color previous = GUI.color;
            foreach (var shelf in shelves)
                Caption(ScreenPoint(shelf.transform.position + Vector3.up * .7f), shelf.Stock ? shelf.Stock.displayName : "空货架", Gold);
            Vector2 wrap = ScreenPoint(table.transform.position + Vector3.up * .75f);
            Caption(wrap, slots, table.IsHoldInteracting ? Color.yellow : Gold);
            if (table.IsHoldInteracting) ProgressBar(wrap, table.HoldProgress01, Color.yellow);
            Vector2 meter = ScreenPoint(oven.transform.position + Vector3.up * .85f);
            Caption(meter, progress, oven.Stage == MicrowaveStage.Hot ? Mint : Gold);
            if (oven.HasItem) ProgressBar(meter, oven.Progress01, oven.Stage == MicrowaveStage.Hot ? Mint : oven.IsRunning ? Gold : Color.red);
            foreach (var guest in shop.Customers)
            {
                if (!guest || guest.State == CustomerState.Leaving) continue;
                Vector2 top = ScreenPoint(guest.transform.position + Vector3.up * .78f);
                Caption(top, guest.Data.displayName, Color.white);
                if (guest.HasBubble) Caption(top - Vector2.up * line, guest.BubbleText, guest.BubbleColor);
                else if (guest.State == CustomerState.Sleeping) Caption(top - Vector2.up * line, "Zzz…", Color.cyan);
                else Caption(top - Vector2.up * line, guest.DemandText, Mint);
            }
            foreach (var card in loose)
            {
                if (!card || !card.isActiveAndEnabled) continue;
                Vector2 below = ScreenPoint(card.transform.position + Vector3.down * .5f);
                Caption(below, card.DisplayName, card.IsHeld ? Gold : Color.white);
                Caption(below + Vector2.up * line, tags[card.CurrentTags], Color.white);
            }
            var texts = HitstopManager.Instance.FloatingTexts;
            for (int index = 0; index < texts.Count; index++)
            {
                var entry = texts[index];
                Color tint = entry.Color;
                tint.a = 1 - entry.Progress * entry.Progress;
                Caption(ScreenPoint(entry.WorldPosition), entry.Text, tint);
            }
            var target = shop.Player.Target;
            if (target != null && !table.IsHoldInteracting)
            {
                Vector2 hint = ScreenPoint(target.Transform.position + Vector3.down * .72f);
                if (target is ItemCard) hint = ScreenPoint(target.Transform.position + Vector3.up * .6f);
                Caption(hint, prompt, Mint);
            }
            Fill(new Rect(0, 0, Screen.width, line * 2 + 4), Ink);
            Caption(new Vector2(Screen.width / 2f, line * .5f), status, Gold, false);
            Caption(new Vector2(Screen.width / 2f, line * 1.5f), Controls, Color.white, false);
            GUI.color = previous;
        }
    }
}
