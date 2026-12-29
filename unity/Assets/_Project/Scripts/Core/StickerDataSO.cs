using UnityEngine;

namespace UniversalVarietyStore
{
    public enum StickerArchetype { TapeCult, BlackMarket, LateWarmth, WeirdMagnet, RetroAppliance, CrossCombo }

    [System.Serializable]
    public struct StickerModifiers
    {
        public int ExtraPricePerStackLayer, ExtraBlindBoxCount, BurntTipBonus, BonusStampsOnPerfect;
        public bool PreventTowerDrop;
        [Min(.01f)] public float GiantTowerMultiplier, HotRevenueMultiplier, PlayerSpeedMultiplier,
            WeirdCustomerWeight, WeirdCustomerMultiplier, MicrowaveSpeedMultiplier, TapeWrapSpeedMultiplier,
            HotGiantTowerMultiplier;

        public static StickerModifiers Default => new()
        {
            GiantTowerMultiplier = 1, HotRevenueMultiplier = 1, PlayerSpeedMultiplier = 1,
            WeirdCustomerWeight = 1, WeirdCustomerMultiplier = 1, MicrowaveSpeedMultiplier = 1,
            TapeWrapSpeedMultiplier = 1, HotGiantTowerMultiplier = 1
        };
    }

    [CreateAssetMenu(menuName = "UniversalVarietyStore/Sticker", fileName = "Sticker")]
    public sealed class StickerDataSO : ScriptableObject
    {
        public string stickerId, displayName;
        public StickerArchetype archetype;
        public Color badgeColor = Color.white;
        public string description, flavorQuip;
        public StickerModifiers effects = StickerModifiers.Default;

        public void ApplyTo(ref StickerModifiers mods)
        {
            mods.ExtraPricePerStackLayer += effects.ExtraPricePerStackLayer;
            mods.PreventTowerDrop |= effects.PreventTowerDrop;
            mods.GiantTowerMultiplier *= effects.GiantTowerMultiplier;
            mods.ExtraBlindBoxCount += effects.ExtraBlindBoxCount;
            mods.BurntTipBonus += effects.BurntTipBonus;
            mods.HotRevenueMultiplier *= effects.HotRevenueMultiplier;
            mods.PlayerSpeedMultiplier *= effects.PlayerSpeedMultiplier;
            mods.BonusStampsOnPerfect += effects.BonusStampsOnPerfect;
            mods.WeirdCustomerWeight *= effects.WeirdCustomerWeight;
            mods.WeirdCustomerMultiplier *= effects.WeirdCustomerMultiplier;
            mods.MicrowaveSpeedMultiplier *= effects.MicrowaveSpeedMultiplier;
            mods.TapeWrapSpeedMultiplier *= effects.TapeWrapSpeedMultiplier;
            mods.HotGiantTowerMultiplier *= effects.HotGiantTowerMultiplier;
        }

        private static StickerDataSO Create(string id, string title, StickerArchetype type, string rule, string quip)
        {
            var sticker = CreateInstance<StickerDataSO>();
            sticker.name = sticker.stickerId = id;
            sticker.displayName = title;
            sticker.archetype = type;
            sticker.description = rule;
            sticker.flavorQuip = quip;
            sticker.badgeColor = type switch
            {
                StickerArchetype.TapeCult => Color.yellow,
                StickerArchetype.BlackMarket => new Color(1, .55f, .75f),
                StickerArchetype.LateWarmth => new Color(1, .64f, .35f),
                StickerArchetype.WeirdMagnet => new Color(.78f, .66f, 1),
                StickerArchetype.RetroAppliance => Color.cyan,
                _ => new Color(.55f, 1, .6f)
            };
            return sticker;
        }

        public static StickerDataSO[] CreateDemoStickers()
        {
            var premium = Create("tape_premium", "胶带溢价定律", StickerArchetype.TapeCult,
                "每多一层加6元，撞墙不散架", "承重墙也得贴两圈。");
            premium.effects.ExtraPricePerStackLayer = 6;
            premium.effects.PreventTowerDrop = true;
            var lover = Create("tape_lover", "社畜也爱斜塔", StickerArchetype.TapeCult,
                "普通客爱上4层及以上巨塔，收益×1.5", "加班餐按楼层报销。");
            lover.effects.GiantTowerMultiplier = 1.5f;
            var box = Create("black_blindbox", "盲盒批发商", StickerArchetype.BlackMarket,
                "每晚门口多一个盲盒", "快递员也不知道寄了啥。");
            box.effects.ExtraBlindBoxCount = 1;
            var burnt = Create("black_burnt_tip", "焦糊风味大师", StickerArchetype.BlackMarket,
                "卖出【糊了】加12元小费", "这是炭烤，不是事故。");
            burnt.effects.BurntTipBonus = 12;
            var hot = Create("warm_hot_bonus", "热乎加倍", StickerArchetype.LateWarmth,
                "【热】商品收益+40%", "暖气费算在里面了。");
            hot.effects.HotRevenueMultiplier = 1.4f;
            var speed = Create("warm_speed_stamp", "暖心脚步轻", StickerArchetype.LateWarmth,
                "移速+18%，完美成交多一枚印章", "脚底抹了黄油。");
            speed.effects.PlayerSpeedMultiplier = 1.18f;
            speed.effects.BonusStampsOnPerfect = 1;
            var weird = Create("weird_magnet", "灵异高客单", StickerArchetype.WeirdMagnet,
                "幽灵和博主权重翻倍，基础收益+50%", "导航已切换到阴间路线。");
            weird.effects.WeirdCustomerWeight = 2;
            weird.effects.WeirdCustomerMultiplier = 1.5f;
            var oven = Create("appliance_turbo_oven", "涡轮微波炉", StickerArchetype.RetroAppliance,
                "加热提速：1.5秒叮，4秒糊", "请系好饭团安全带。");
            oven.effects.MicrowaveSpeedMultiplier = 2;
            var tape = Create("appliance_fast_tape", "工业宽胶带", StickerArchetype.RetroAppliance,
                "长按F打包耗时减半", "手指不在保修范围内。");
            tape.effects.TapeWrapSpeedMultiplier = 2;
            var combo = Create("combo_giant_hot", "巨无霸深夜套餐", StickerArchetype.CrossCombo,
                "3层及以上【热】塔完美成交收益×2", "吃一层，暖一栋。");
            combo.effects.HotGiantTowerMultiplier = 2;
            return new[] { premium, lover, box, burnt, hot, speed, weird, oven, tape, combo };
        }
    }
}
