using System;
using UnityEngine;

namespace UniversalVarietyStore.Wasteland
{
    public sealed class WastelandResourceBank : MonoBehaviour
    {
        public const int PackCost = 10;
        public const int StartingCoins = 30;

        public int Coins { get; private set; } = StartingCoins;
        public int Scrap { get; private set; }
        public int SteelPlates { get; private set; }
        public int ArmoryGear { get; private set; }
        public int MonsterMaterials { get; private set; }
        public bool CanBuyPack => Coins >= PackCost;
        public event Action Changed;
        public event Action<int> ScrapReceived;
        public event Action<PayloadKind, int, int> ProductReceived;

        public bool TryBuyPack()
        {
            if (!CanBuyPack) return false;
            Coins -= PackCost;
            Changed?.Invoke();
            return true;
        }

        public void DepositScrap(int amount)
        {
            Scrap += amount;
            Changed?.Invoke();
            ScrapReceived?.Invoke(amount);
        }

        public void DepositSteelPlates(int amount)
        {
            SteelPlates += amount;
            Changed?.Invoke();
            ProductReceived?.Invoke(PayloadKind.SteelPlate, amount, 0);
        }

        public void DepositGear(int amount, int coinReward = 15)
        {
            ArmoryGear += amount;
            Coins += coinReward;
            Changed?.Invoke();
            ProductReceived?.Invoke(PayloadKind.Gear, amount, coinReward);
        }

        public void DepositMonsterMaterial(int amount, int coinReward = 8)
        {
            MonsterMaterials += amount;
            Coins += coinReward;
            Changed?.Invoke();
            ProductReceived?.Invoke(PayloadKind.MonsterMaterial, amount, coinReward);
        }

        public bool TryConsumeGear(int amount)
        {
            if (amount <= 0 || ArmoryGear < amount) return false;
            ArmoryGear -= amount;
            Changed?.Invoke();
            return true;
        }

        public bool TrySpendScrap(int amount)
        {
            if (amount <= 0 || Scrap < amount) return false;
            Scrap -= amount;
            Changed?.Invoke();
            return true;
        }

        internal void Deliver(PayloadKind payload, GridEntity site, int amount)
        {
            if (site && site.ReceivePayload(payload)) return;
            switch (payload)
            {
                case PayloadKind.Scrap: DepositScrap(amount); break;
                case PayloadKind.MonsterMaterial: DepositMonsterMaterial(amount); break;
                case PayloadKind.SteelPlate: DepositSteelPlates(1); break;
                case PayloadKind.Gear: DepositGear(1); break;
            }
        }
    }
}
