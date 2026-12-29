using System.Collections.Generic;
using UnityEngine;

namespace UniversalVarietyStore
{
    public enum BagExpression { Normal, Sweating, Happy }

    public static class RuntimeSpriteFactory
    {
        public enum Shape { Card, Outline, Shadow, Glow, Ring, Tape, Bag, Vignette }
        private static readonly Dictionary<(Shape, BagExpression), Sprite> cache = new();

        private static WhiteboxArtSetSO art;
        public static void Bind(WhiteboxArtSetSO set) => art = set;
        public static Sprite Card => Get(Shape.Card, art ? art.card : null);
        public static Sprite Highlight => Get(Shape.Outline, art ? art.highlight : null);
        public static Sprite Shadow => Get(Shape.Shadow, art ? art.shadow : null);
        public static Sprite Glow => Get(Shape.Glow, art ? art.glow : null);
        public static Sprite SoundRing => Get(Shape.Ring, art ? art.soundRing : null);
        public static Sprite Tape => Get(Shape.Tape, art ? art.tape : null);
        public static Sprite Vignette => Get(Shape.Vignette, art ? art.vignette : null);
        public static Sprite PaperBag(BagExpression face) => Get(Shape.Bag, art ? art.PaperBag(face) : null, face);

        // 统一宽度为一个世界单位，阴影和胶带保留各自的宽高比。
        private static Sprite Get(Shape shape, Sprite asset, BagExpression face = default)
        {
            if (asset) return asset;
            var key = (shape, face);
            if (cache.TryGetValue(key, out Sprite sprite) && sprite) return sprite;
            var texture = CreateTexture(shape, face);
            sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f,
                texture.width, 0, SpriteMeshType.FullRect);
            sprite.name = texture.name;
            return cache[key] = sprite;
        }

        public static Texture2D CreateTexture(Shape shape, BagExpression face = default)
        {
            var pixels = CreatePixels(shape, face, out int width, out int height);
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = shape == Shape.Bag ? FilterMode.Point : FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp, name = shape.ToString()
            };
            texture.SetPixels32(pixels);
            texture.Apply(false);
            return texture;
        }

        public static Color32[] CreatePixels(Shape shape, BagExpression face, out int width, out int height)
        {
            width = shape == Shape.Bag ? 32 : 128;
            height = shape switch { Shape.Shadow => 40, Shape.Tape => 32, _ => width };
            var pixels = new Color32[width * height];
            for (int row = 0; row < height; row++)
            for (int column = 0; column < width; column++)
            {
                float horizontal = (column + .5f) * 2 / width - 1;
                float vertical = (row + .5f) * 2 / height - 1;
                pixels[row * width + column] = shape == Shape.Bag
                    ? BagPixel(column, row, face) : Pixel(shape, horizontal, vertical);
            }
            return pixels;
        }

        private static Color Pixel(Shape shape, float horizontal, float vertical)
        {
            float radius = Mathf.Sqrt(horizontal * horizontal + vertical * vertical);
            switch (shape)
            {
                case Shape.Vignette:
                    return new Color(1, 1, 1, Mathf.InverseLerp(.28f, .68f, radius * .5f));
                case Shape.Glow:
                    return new Color(1, 1, 1, Mathf.Pow(Mathf.Max(0, 1 - radius), 2));
                case Shape.Shadow:
                    return new Color(.08f, .04f, .14f, .4f * Mathf.Clamp01((1 - radius) * 4));
                case Shape.Ring:
                    return new Color(1, 1, 1, Mathf.Clamp01(2 - Mathf.Abs(radius - .96f) * 64));
                case Shape.Tape:
                    if (Mathf.Abs(horizontal) > .96f + .035f * Mathf.Sin(vertical * 28)) return Color.clear;
                    return new Color(1, .78f, Mathf.Abs(vertical) > .8f ? .45f : .08f, .92f);
                default:
                    float corner = new Vector2(Mathf.Max(0, Mathf.Abs(horizontal) - .79f),
                        Mathf.Max(0, Mathf.Abs(vertical) - .79f)).magnitude;
                    Color inside = shape == Shape.Outline ? new Color(1, 1, 1, 0) : Color.white;
                    Color pixel = Color.Lerp(inside, Color.white, (corner - .11f) * 64);
                    pixel.a *= Mathf.Clamp01((.21f - corner) * 64);
                    return pixel;
            }
        }

        private static Color BagPixel(int column, int row, BagExpression face)
        {
            int side = Mathf.Min(column, 31 - column);
            int eye = Mathf.Abs(side - 10);
            Color ink = new Color32(59, 37, 44, 255);
            if (row == 0 || side == 0 || row == 31) return Color.white;
            if (side < 3 || row < 3 || row == 29) return new Color32(181, 112, 61, 255);
            if (face == BagExpression.Sweating && Mathf.Abs(column - 25) + Mathf.Abs(row - 20) / 2 <= 1)
                return Color.cyan;
            if (face == BagExpression.Happy)
            {
                if (eye <= 2 && row == 19 - eye || side >= 12 && row == 23 - side) return ink;
                if (eye <= 2 && row == 13) return new Color32(255, 128, 100, 255);
            }
            else if (eye <= 1 && row >= 15 && row <= 19 || side >= 13 && row == 10 ||
                     face == BagExpression.Sweating && eye <= 2 && row == side + 12) return ink;
            return new Color32(243, 193, 119, 255);
        }
    }
}
