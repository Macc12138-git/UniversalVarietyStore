using UnityEngine;

namespace UniversalVarietyStore
{
    [CreateAssetMenu(menuName = "UniversalVarietyStore/Whitebox Art Set", fileName = "WhiteboxArtSet")]
    public sealed class WhiteboxArtSetSO : ScriptableObject
    {
        public Sprite card, highlight, shadow, glow, soundRing, tape;
        public Sprite bagNormal, bagSweating, bagHappy, vignette;

        public Sprite PaperBag(BagExpression face) => face switch
        {
            BagExpression.Sweating => bagSweating,
            BagExpression.Happy => bagHappy,
            _ => bagNormal
        };
    }
}
