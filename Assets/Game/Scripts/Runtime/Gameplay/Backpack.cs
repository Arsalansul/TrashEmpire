using System;

namespace TrashEmpire
{
    // Quantities are saved in Cargo enum order. Priority only affects automatic guidance.
    internal sealed class Backpack
    {
        internal const int Kinds = (int)Cargo.Crate + 1;
        readonly int[] quantities = new int[Kinds];
        readonly Cargo[] priority = { Cargo.Crate, Cargo.Block, Cargo.Flakes, Cargo.Bale,
            Cargo.SortedGlass, Cargo.Cardboard, Cargo.Glass, Cargo.Bottle };

        public int Count { get; private set; }
        public int Types { get; private set; }
        public Cargo LastAdded { get; private set; }
        public int this[Cargo kind] => quantities[(int)kind];
        public Cargo Primary
        {
            get
            {
                foreach (var kind in priority)
                    if (this[kind] > 0) return kind;
                return Cargo.Bottle;
            }
        }

        public int Occupied(int fold)
        {
            int boxes = this[Cargo.Cardboard];
            return Count - boxes + (boxes + fold - 1) / fold;
        }

        public bool Fits(Cargo kind, int slots, int fold, bool mixed)
        {
            if (!mixed && Count > 0 && this[kind] == 0) return false;
            int occupied = Occupied(fold);
            return occupied < slots || occupied == slots && kind == Cargo.Cardboard && this[kind] % fold != 0;
        }

        public void Add(Cargo kind)
        {
            if (quantities[(int)kind]++ == 0) Types++;
            Count++;
            LastAdded = kind;
        }

        public void Remove(Cargo kind)
        {
            if (this[kind] <= 0) throw new InvalidOperationException("Missing cargo: " + kind);
            if (--quantities[(int)kind] == 0) Types--;
            Count--;
        }

        public int[] Capture() => Types > 1 ? (int[])quantities.Clone() : null;

        static Cargo Legacy(ShiftSnapshot data) => data.glass ? Cargo.Glass :
            data.processed ? Cargo.Flakes : data.cargo;

        public static bool Valid(ShiftSnapshot data, ShiftConfig config)
        {
            int slots = data.next > Upgrade.Backpack ? (ShiftModel.Tier(config,data.equipment is { Length: > 0 } ? data.equipment[0] : 0)?.slots ?? config.backpackCapacity) : config.startingCapacity;
            int fold = config.playground ? Math.Max(1,config.playground.boxesPerSlot) : 1;
            if (data.count < 0 || (uint)Legacy(data) >= Kinds) return false;
            if (data.contents == null || data.contents.Length == 0)
                return data.count <= slots * (Legacy(data)==Cargo.Cardboard ? fold : 1);
            if (data.contents.Length != Kinds || data.next == Upgrade.Backpack) return false;
            long total = 0;
            foreach (var n in data.contents)
            {
                if (n < 0) return false;
                total += n;
            }
            long boxes = data.contents[(int)Cargo.Cardboard];
            return total == data.count && total - boxes + (boxes + fold - 1)/fold <= slots;
        }

        public void Restore(ShiftSnapshot data)
        {
            Array.Clear(quantities,0,Kinds);
            if (data.contents?.Length == Kinds) Array.Copy(data.contents,quantities,Kinds);
            else quantities[(int)Legacy(data)] = data.count;
            Count = Types = 0;
            foreach (var n in quantities)
            {
                Count += n;
                if (n > 0) Types++;
            }
            LastAdded = Primary;
        }
    }
}
