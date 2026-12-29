using UnityEngine;

namespace UniversalVarietyStore
{
    [System.Flags]
    public enum ItemTag
    {
        None = 0, Hot = 1 << 0, Cold = 1 << 1, Sweet = 1 << 2, Weird = 1 << 3,
        Bright = 1 << 4, Loud = 1 << 5, Burnt = 1 << 6
    }

    public static class ItemTagExtensions
    {
        public static bool HasAll(this ItemTag tags, ItemTag required) => (tags & required) == required;
        public static bool HasAny(this ItemTag tags, ItemTag mask) => (tags & mask) != 0;
        public static ItemTag Heated(this ItemTag tags) => (tags & ~ItemTag.Cold) | ItemTag.Hot;

        public static string Label(this ItemTag tags)
        {
            string result = string.Empty;
            for (int bit = 1; bit <= (int)ItemTag.Burnt; bit <<= 1)
            {
                if (!tags.HasAny((ItemTag)bit)) continue;
                result += (ItemTag)bit switch
                {
                    ItemTag.Hot => "【热】", ItemTag.Cold => "【冷】", ItemTag.Sweet => "【甜/香】",
                    ItemTag.Weird => "【怪/冲】", ItemTag.Bright => "【亮】", ItemTag.Loud => "【响】",
                    _ => "【糊了】"
                };
            }
            return result;
        }

        public static Color TagColor(this ItemTag tag) => tag switch
        {
            ItemTag.Hot => new Color(1, .32f, .18f), ItemTag.Cold => Color.cyan,
            ItemTag.Sweet => new Color(1, .52f, .76f), ItemTag.Weird => new Color(.76f, .4f, 1),
            ItemTag.Bright => Color.green, ItemTag.Loud => Color.yellow,
            ItemTag.Burnt => new Color(.32f, .21f, .18f), _ => Color.white
        };
    }
}
