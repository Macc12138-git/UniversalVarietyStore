using UnityEngine;

namespace UniversalVarietyStore
{
    [CreateAssetMenu(menuName = "UniversalVarietyStore/Item", fileName = "Item")]
    public sealed class ItemDataSO : ScriptableObject
    {
        public string itemId, displayName;
        public ItemTag baseTags;
        public Color cardColor = Color.white;
        [Min(0)] public int basePrice = 10;
        public bool explodesInMicrowave, triggersSoundOnLand;
        public string hitFaceQuip;

        public static ItemDataSO[] CreateWhiteboxStock() => new[]
        {
            CreateRuntime("rice", "原味饭团", ItemTag.None, Color.white, hitFaceQuip: "饭团不是棒球！"),
            CreateRuntime("cola", "冰可乐", ItemTag.Cold, Color.blue, hitFaceQuip: "这下真醒了！"),
            CreateRuntime("chicken", "尖叫鸡", ItemTag.Loud, Color.yellow, triggersSoundOnLand: true, hitFaceQuip: "到底谁在叫？！"),
            CreateRuntime("glow", "荧光棒", ItemTag.Bright, Color.green, hitFaceQuip: "满眼都是星星！"),
            CreateRuntime("battery", "干电池", ItemTag.None, Color.gray, explodesInMicrowave: true, hitFaceQuip: "我又不缺电！")
        };

        public static ItemDataSO CreateRuntime(string itemId, string displayName, ItemTag baseTags,
            Color cardColor, int basePrice = 10, bool explodesInMicrowave = false,
            bool triggersSoundOnLand = false, string hitFaceQuip = "")
        {
            var data = CreateInstance<ItemDataSO>();
            data.name = data.itemId = itemId;
            data.displayName = displayName;
            data.baseTags = baseTags;
            data.cardColor = cardColor;
            data.basePrice = basePrice;
            data.explodesInMicrowave = explodesInMicrowave;
            data.triggersSoundOnLand = triggersSoundOnLand;
            data.hitFaceQuip = hitFaceQuip;
            return data;
        }
    }
}
