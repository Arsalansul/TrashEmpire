using System;

namespace TrashEmpire
{
    public enum Upgrade { Backpack, Crusher, Assistant, Park, Complete }

    public sealed class ShiftModel
    {
        internal ShiftConfig Config { get; }
        public event Action Changed;
        public Upgrade Next { get; private set; }
        public int Cash { get; private set; }
        public int Count { get; private set; }
        public int Cleaned { get; private set; }
        public int Total { get; }
        public int Capacity => Has(Upgrade.Backpack) ? Config.backpackCapacity : Config.startingCapacity;
        public bool Full => Count == Capacity;
        public bool Has(Upgrade upgrade) => Next > upgrade;
        public bool Ready => Next != Upgrade.Complete && Cash >= Price(Next)
            && (Next != Upgrade.Park || Cleaned == Total);

        public ShiftModel(int total, ShiftConfig config)
        {
            if (total <= 0) throw new ArgumentOutOfRangeException(nameof(total));
            Config = config;
            Total = total;
        }

        public int Price(Upgrade upgrade) => upgrade switch
        {
            Upgrade.Backpack => Config.backpackCost,
            Upgrade.Crusher => Config.crusherCost,
            Upgrade.Assistant => Config.assistantCost,
            Upgrade.Park => Config.parkCost,
            _ => throw new ArgumentOutOfRangeException(nameof(upgrade))
        };

        public void Collect(bool original, bool assistant)
        {
            if (!assistant && Full) throw new InvalidOperationException("Backpack full");
            if (!assistant) Count++;
            if (original) Cleaned++;
            Changed?.Invoke();
        }

        public void Sell(bool processed, bool assistant)
        {
            if (!assistant && Count == 0) return;
            if (!assistant) Count--;
            Cash += processed && Has(Upgrade.Crusher) ? Config.processedPrice : Config.salePrice;
            Changed?.Invoke();
        }

        public bool Buy(Upgrade upgrade)
        {
            if (Next != upgrade || !Ready) return false;
            Cash -= Price(Next);
            Next++;
            Changed?.Invoke();
            return true;
        }
    }
}
