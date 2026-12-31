using UnityEngine;

namespace UniversalVarietyStore.Wasteland
{
    public enum PayloadKind { Scrap, SteelPlate, Gear, MonsterMaterial }

    public sealed class WastelandArtSetSO : ScriptableObject
    {
        public Sprite tableMat;
        public Sprite concreteGrain;
        public Sprite hazardStripe;
        public Sprite workPad;
        public Sprite progressBack;
        public Sprite progressFill;
        public Sprite cardBody;
        public Sprite cardHeader;
        public Sprite frame;
        public Sprite reactor;
        public Sprite mine;
        public Sprite furnace;
        public Sprite armory;
        public Sprite survivor;
        public Sprite scrap;
        public Sprite plate;
        public Sprite gear;
        public Sprite monsterMaterial;
        public Sprite raider;
        public Sprite armedBadge;
        public Sprite portDot;
        public Material wireMaterial;
        public Texture2D conveyorBelt;
        public Material conveyorMaterial;
        public Sprite blueprintBlock;
        public Sprite blueprintGrid;
        public Sprite pack;

        public (string label, Sprite icon, Color32 headerColor) Appearance(PayloadKind payload) => payload switch
        {
            PayloadKind.Scrap => ("废铁矿石", scrap, new Color32(247, 173, 60, 255)),
            PayloadKind.SteelPlate => ("钢板", plate, new Color32(125, 198, 224, 255)),
            PayloadKind.Gear => ("制式装备", gear, new Color32(115, 213, 156, 255)),
            PayloadKind.MonsterMaterial => ("魔物素材", monsterMaterial, new Color32(167, 95, 224, 255)),
            _ => throw new System.ArgumentOutOfRangeException(nameof(payload))
        };

        public (string title, Sprite icon, Color tint) Appearance(CardKind kind) => kind switch
        {
            CardKind.Warehouse => ("避难所反应炉", reactor, new Color32(223, 159, 53, 255)),
            CardKind.Mine => ("废铁矿脉", mine, new Color32(60, 77, 90, 255)),
            CardKind.Furnace => ("熔炉", furnace, new Color32(217, 101, 59, 255)),
            CardKind.Armory => ("军械台", armory, new Color32(72, 137, 181, 255)),
            CardKind.Survivor => ("幸存者", survivor, new Color32(34, 91, 71, 255)),
            CardKind.Raider => ("掠夺者", raider, new Color32(157, 34, 42, 255)),
            CardKind.Malice => ("集结迎战", raider, new Color32(175, 40, 43, 255)),
            CardKind.Scrap => ("废铁", scrap, new Color32(188, 130, 86, 255)),
            CardKind.Pack => ("补给包", pack, new Color32(223, 163, 58, 255)),
            _ => throw new System.ArgumentOutOfRangeException(nameof(kind))
        };
    }
}
