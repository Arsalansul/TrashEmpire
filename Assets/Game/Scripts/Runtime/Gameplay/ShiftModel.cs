using System;

namespace TrashEmpire
{
    public enum Upgrade { Backpack, Crusher, Assistant, Park, Complete }

    public sealed class ShiftModel
    {
        public const int MaxCapacity = 10;
        public const int SalePrice = 5;
        public const int ProcessedPrice = 10;
        public event Action Changed;
        public Upgrade Next { get; private set; }
        public int Cash { get; private set; }
        public int Count { get; private set; }
        public int Cleaned { get; private set; }
        public int Total { get; }
        public int Capacity => Has(Upgrade.Backpack) ? MaxCapacity : 5;
        public bool Full => Count == Capacity;
        public bool Has(Upgrade upgrade) => Next > upgrade;
        public bool Ready => Next != Upgrade.Complete && Cash >= Price(Next)
            && (Next != Upgrade.Park || Cleaned == Total);

        public ShiftModel(int total)
        {
            if (total <= 0) throw new ArgumentOutOfRangeException(nameof(total));
            Total = total;
        }

        public static int Price(Upgrade upgrade) => upgrade switch
        {
            Upgrade.Backpack => 25,
            Upgrade.Crusher => 100,
            Upgrade.Assistant => 200,
            Upgrade.Park => 500,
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
            Cash += processed && Has(Upgrade.Crusher) ? ProcessedPrice : SalePrice;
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
