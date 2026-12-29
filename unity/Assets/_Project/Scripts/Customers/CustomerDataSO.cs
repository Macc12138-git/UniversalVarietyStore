using UnityEngine;

namespace UniversalVarietyStore
{
    [CreateAssetMenu(menuName = "UniversalVarietyStore/Customer", fileName = "Customer")]
    public sealed class CustomerDataSO : ScriptableObject
    {
        public string customerId, displayName;
        public Color cardColor = Color.white;
        [Range(0, 1)] public float alpha = 1;
        [Min(.1f)] public float moveSpeed = 1.8f;
        [Min(0)] public float rewardMultiplier = 1, fallsAsleepAfterSeconds;
        public bool emitsGlow, flashesCamera, wantsBurntOrCombined;
        public ItemTag[] demandPool;
        public string[] perfectQuips, partialQuips, wrongQuips, wakeQuips, giantTowerQuips;

        private static CustomerDataSO Profile(string id, string title, Color color, params ItemTag[] demands)
        {
            var profile = CreateInstance<CustomerDataSO>();
            profile.name = profile.customerId = id;
            profile.displayName = title;
            profile.cardColor = color;
            profile.demandPool = demands;
            return profile;
        }

        public static CustomerDataSO[] CreateWhiteboxCustomers()
        {
            var coder = Profile("coder", "黑眼圈程序员", new Color(.44f, .55f, .7f),
                ItemTag.Cold | ItemTag.Loud, ItemTag.Hot | ItemTag.Loud);
            coder.moveSpeed = 1.05f;
            coder.fallsAsleepAfterSeconds = 6;
            coder.perfectQuips = new[] { "这口下去，编译过了！", "鸡叫了！我下班了！" };
            coder.partialQuips = new[] { "先上线，明天修……" };
            coder.wrongQuips = new[] { "这需求谁改的？" };
            coder.wakeQuips = new[] { "没睡！在等编译！", "谁把闹钟扔来了？！" };
            coder.giantTowerQuips = new[] { "救命！栈溢出了！", "这得开几层线程？！" };

            var ghost = Profile("ghost", "怕黑加班幽灵", new Color(.73f, 1, 1), ItemTag.Bright | ItemTag.Hot);
            ghost.alpha = .63f;
            ghost.emitsGlow = true;
            ghost.rewardMultiplier = 2;
            ghost.perfectQuips = new[] { "暖到我有体温了！", "今晚敢走夜路啦！" };
            ghost.partialQuips = new[] { "凑合做个小夜灯吧……" };
            ghost.wrongQuips = new[] { "我怕黑，不怕你！" };
            ghost.giantTowerQuips = new[] { "别盖楼！我有坟了！" };

            var blogger = Profile("blogger", "深夜探店博主", new Color(.96f, .45f, .83f), ItemTag.Burnt);
            blogger.flashesCamera = blogger.wantsBurntOrCombined = true;
            blogger.perfectQuips = new[] { "焦得很有层次！", "家人们，能吃的联名！" };
            blogger.partialQuips = new[] { "先剪个预告吧。" };
            blogger.wrongQuips = new[] { "毫无节目效果！", "太正常了，重拍！" };
            blogger.giantTowerQuips = new[] { "竖屏都装不下！", "航拍！快上航拍！" };
            return new[] { coder, ghost, blogger };
        }
    }
}
