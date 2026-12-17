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
        public ProductionLine Line { get; }
        public bool CarryingProduct { get; private set; }
        public int Count { get; private set; }
        public int Cleaned { get; private set; }
        public int Total { get; }
        public int Capacity => Has(Upgrade.Backpack) ? Config.backpackCapacity : Config.startingCapacity;
        public bool Full => Count == Capacity;
        public bool Has(Upgrade upgrade) => Next > upgrade;
        public bool Ready => Next != Upgrade.Complete && Cash >= Price(Next)
            && (Next != Upgrade.Park || Cleaned == Total);

        public ShiftModel(int total, ShiftConfig config, ProductionLine line)
        {
            if (total <= 0) throw new ArgumentOutOfRangeException(nameof(total));
            Config = config;
            Line = line;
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
            if (!assistant && (Full || CarryingProduct)) throw new InvalidOperationException("Backpack full");
            if (!assistant) Count++;
            if (original) Cleaned++;
            Changed?.Invoke();
        }

        public void AdvanceProduction(float dt)
        {
            if (Line.Advance(dt)) Changed?.Invoke();
        }

        public bool Deposit()
        {
            if (!Has(Upgrade.Crusher) || Count == 0 || CarryingProduct || !Line.Load()) return false;
            Count--;
            Changed?.Invoke();
            return true;
        }

        public bool PickUpProduct()
        {
            if (Full || (Count > 0 && !CarryingProduct) || !Line.Take()) return false;
            CarryingProduct = true;
            Count++;
            Changed?.Invoke();
            return true;
        }

        public void Sell(bool assistant)
        {
            if (!assistant && Count == 0) return;
            Cash += !assistant && CarryingProduct ? Line.Recipe.unitPrice : Config.salePrice;
            if (!assistant)
            {
                Count--;
                if (Count == 0) CarryingProduct = false;
            }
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
