using System;

namespace TrashEmpire
{
    public enum Upgrade { Backpack, Crusher, Assistant, Conveyor, Park, Complete }

    // Zero keeps all pickups enabled for existing saves.
    [Flags]
    internal enum PickupBlock { None = 0, Plastic = 1, Cardboard = 2, Glass = 4, Paused = 8,
        Materials = Plastic | Cardboard | Glass }

    public sealed class ShiftModel
    {
        internal ShiftTutorial Tutorial { get; } = new();
        internal ResidentState Residents { get; set; } = new();
        internal bool Operational(int area) => !Residents.districts[area].EnterpriseDown;
        internal ShiftConfig Config { get; }
        public event Action Changed;
        public Upgrade Next { get; private set; }
        public int Cash { get; private set; }
        public int Sold { get; private set; }
        public int Paid { get; private set; }
        public int Completed { get; private set; }
        public int Remaining => Next == Upgrade.Complete ? 0 : Math.Max(0, Price(Next) - Paid);
        public bool CanBuild => Next is Upgrade.Crusher or Upgrade.Conveyor or Upgrade.Park;
        public bool Unlocked => Next != Upgrade.Complete &&
            (Next is not (Upgrade.Conveyor or Upgrade.Park) || Cleaned == Total);
        public float Elapsed { get; private set; }
        public bool Finished { get; private set; }
        public bool ResultsSeen { get; private set; }
        public bool FullTimer { get; private set; } = true;

        internal void Finish()
        {
            if (Finished) return;
            Finished = true;
            Notify();
        }

        internal void AcknowledgeResults()
        {
            if (!Finished || ResultsSeen) return;
            ResultsSeen = true;
            Notify();
        }
        float delivery;
        public float DeliveryProgress => Has(Upgrade.Conveyor) && Line.Output > 0
            ? delivery / Config.district.deliveryInterval : 0;
        public ProductionLine Line { get; }
        public Cargo Load { get; private set; }
        internal PickupBlock Blocked { get; private set; }
        internal bool AutoPickup => (Blocked & PickupBlock.Paused) == 0 &&
            (Blocked & PickupBlock.Materials) != PickupBlock.Materials;

        internal void TogglePickup(PickupBlock option)
        {
            if (option == PickupBlock.Paused && (Blocked & PickupBlock.Materials) == PickupBlock.Materials)
                Blocked = PickupBlock.None;
            else
                Blocked ^= option;
            Notify();
        }

        internal bool AllowsPickup(Cargo kind) => kind switch
        {
            Cargo.Bottle => AutoPickup && (Blocked & PickupBlock.Plastic) == 0,
            Cargo.Cardboard => AutoPickup && (Blocked & PickupBlock.Cardboard) == 0,
            Cargo.Glass => AutoPickup && (Blocked & PickupBlock.Glass) == 0,
            _ => true
        };

        // Temporary protection for an explicit output route. Never overwrite the saved pickup filters.
        internal Stop? ReservedOutput { get; set; }
        internal bool CanTakeProduct(Stop station,Cargo kind) =>
            (!ReservedOutput.HasValue || ReservedOutput==station) && CanCarry(kind);
        internal bool CanPickUp(Cargo kind) => !ReservedOutput.HasValue && AllowsPickup(kind) && CanCarry(kind);
        public bool Glass => Load == Cargo.Glass;
        internal bool CanCarry(Cargo kind) => !Full && (Count == 0 || Load == kind);
        internal void Add(Cargo kind)
        {
            if (!CanCarry(kind)) throw new InvalidOperationException("Incompatible cargo");
            Load = kind;
            Count++;
            Notify();
        }
        internal void Remove()
        {
            if (Count == 0) throw new InvalidOperationException("Empty backpack");
            if (--Count == 0) Load = Cargo.Bottle;
            Notify();
        }
        internal int Pay(int due)
        {
            int amount = Math.Min(Cash, due);
            Cash -= amount;
            return amount;
        }
        internal void ParkChanged() => Notify();
        internal void CollectGlass()
        {
            if (Full || Count > 0 && !Glass) throw new InvalidOperationException("Incompatible cargo");
            Add(Cargo.Glass);
        }

        public bool CarryingProduct => Load == Cargo.Flakes;
        public int Count { get; private set; }
        public int Cleaned { get; private set; }
        public int Total { get; }
        int Slots => Has(Upgrade.Backpack) ? Config.backpackCapacity : Config.startingCapacity;
        internal int BoxesPerSlot => MarketOpen ? Math.Max(1,Config.playground.boxesPerSlot) : 1;
        internal int CardboardCapacity => Slots*BoxesPerSlot;
        public int Capacity => Load==Cargo.Cardboard ? CardboardCapacity : Slots;
        internal int VisibleLoad => Load==Cargo.Cardboard ? (Count+BoxesPerSlot-1)/BoxesPerSlot : Count;
        public bool Full => Count == Capacity;
        public bool Has(Upgrade upgrade) => Next > upgrade;
        public bool Ready => Unlocked && Cash >= Remaining;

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
            Upgrade.Conveyor => Config.conveyorCost,
            Upgrade.Park => Config.parkCost,
            _ => throw new ArgumentOutOfRangeException(nameof(upgrade))
        };

        public void Collect(bool original, bool assistant)
        {
            if (!assistant && !CanCarry(Cargo.Bottle)) throw new InvalidOperationException("Backpack full");
            if (!assistant) Count++;
            if (original) Cleaned++;
            Notify();
        }

        public void AdvanceProduction(float dt, bool reserve = false)
        {
            if (!Finished) Elapsed += dt;
            bool changed = false;
            if (!reserve && Has(Upgrade.Conveyor) && Line.Output > 0)
            {
                delivery += dt;
                while (delivery >= Config.district.deliveryInterval && Line.Take())
                {
                    delivery -= Config.district.deliveryInterval;
                    Cash += Line.Recipe.unitPrice;
                    Sold++;
                    changed = true;
                }
            }
            if (reserve || Line.Output == 0) delivery = 0;
            if (Operational(0)) changed |= Line.Advance(dt);
            if (changed) Notify();
        }

        public bool Deposit()
        {
            if (!Operational(0) || !Has(Upgrade.Crusher) || Count == 0 || Load != Cargo.Bottle || !Line.Load()) return false;
            Count--;
            Notify();
            return true;
        }

        public bool PickUpProduct()
        {
            if (Has(Upgrade.Conveyor) || !CanTakeProduct(Stop.Crusher,Cargo.Flakes) || !Line.Take()) return false;
            Add(Cargo.Flakes);
            return true;
        }

        internal void ContractIncome(int amount)
        {
            Cash += amount;
            Notify();
        }

        internal void SellAssistantBatch(int count, int? revenue = null)
        {
            if (count <= 0) return;
            Sold += count;
            Cash += revenue ?? count * Config.salePrice;
            Notify();
        }

        internal bool PlaygroundOpen { get; set; }
        internal bool MarketOpen { get; set; }

        internal Kiosk? Buyer(Cargo item) => Config.trade.Destination(item) switch
        {
            Kiosk.Playground when !PlaygroundOpen => Kiosk.Residential,
            Kiosk.Market when !MarketOpen => Kiosk.Residential,
            var destination => destination
        };

        internal int Price(Cargo item, Kiosk kiosk) => Buyer(item) != kiosk ? 0 : (kiosk, item) switch
        {
            (Kiosk.Playground, Cargo.Cardboard) => Config.trade.cardboard,
            (Kiosk.Playground, Cargo.Bale) => Config.trade.bale,
            (Kiosk.Playground, Cargo.Block) => Config.trade.block,
            (Kiosk.Market, Cargo.Glass) => Config.trade.glass,
            (Kiosk.Market, Cargo.SortedGlass) => Config.trade.sortedGlass,
            (_, Cargo.Glass) => Config.park.glassPrice,
            (_, Cargo.SortedGlass) => Config.factory.glassPrice,
            (_, Cargo.Flakes) => Line.Recipe.unitPrice,
            (_, Cargo.Cardboard) => Config.playground.boxPrice,
            (_, Cargo.Block) => Config.playground.blockPrice,
            (_, Cargo.Bale) => Config.playground.balePrice,
            _ => Config.salePrice
        };

        public void Sell(bool assistant) => Sell(assistant, Kiosk.Residential);

        internal void Sell(bool assistant, Kiosk kiosk)
        {
            if (!assistant && (Count == 0 || Buyer(Load) != kiosk)) return;
            Sold++;
            if (!assistant && CarryingProduct) Tutorial.Complete(Lessons.Recycling);
            Cash += assistant ? Config.salePrice : Price(Load, kiosk);
            if (!assistant)
            {
                Count--;
                if (Count == 0) Load = Cargo.Bottle;
            }
            Notify();
        }

        internal ShiftSnapshot Capture() => new()
        {
            lessons = Tutorial.Progress,
            next = Next, cash = Cash, paid = Paid, completed = Completed, sold = Sold,
            blocked = Blocked, cargo = Load, count = Count, glass = Glass, processed = CarryingProduct, elapsed = Elapsed, delivery = delivery,
            shiftFinished = Finished, resultsSeen = ResultsSeen, fullTimer = FullTimer,
            input = Line.Input, output = Line.Output, progress = Line.Progress
        };

        internal bool Compatible(ShiftSnapshot data) =>
            data.next >= Upgrade.Backpack && data.next <= Upgrade.Complete &&
            data.cash >= 0 && data.paid >= 0 && data.completed >= 0 &&
            data.completed <= Config.district.quests.Length &&
            data.count >= 0 && data.count <= Config.backpackCapacity *
                (data.cargo==Cargo.Cardboard && !data.glass && !data.processed && Config.playground
                    ? Math.Max(1,Config.playground.boxesPerSlot) : 1) &&
            data.input >= 0 && data.input <= Line.Recipe.inputCapacity &&
            data.output >= 0 && data.output <= Line.Capacity && data.progress is >= 0 and <= 1;

        internal void Restore(ShiftSnapshot data)
        {
            Tutorial.Progress = data.lessons;
            Blocked = data.blocked;
            Next = data.next;
            Cash = data.cash;
            Paid = data.paid;
            Completed = data.completed;
            Sold = data.sold;
            Count = data.count;
            Load = data.glass ? Cargo.Glass : data.processed ? Cargo.Flakes : data.cargo;
            Elapsed = data.elapsed;
            Finished = data.shiftFinished;
            ResultsSeen = Finished && data.resultsSeen;
            FullTimer = data.fullTimer || data.next != Upgrade.Complete;
            delivery = data.delivery;
            Cleaned = Array.FindAll(data.street, present => !present).Length;
            Line.Restore(data.input, data.output, data.progress);
        }

        void Notify()
        {
            if (Config.district)
            {
                var quests = Config.district.quests;
                while (Completed < quests.Length && quests[Completed].Met(this))
                    Cash += quests[Completed++].reward;
            }
            Changed?.Invoke();
        }

        public bool Buy(Upgrade upgrade)
        {
            if (Next != upgrade || !Unlocked || (!Ready && (!CanBuild || Cash == 0))) return false;
            int contribution = Math.Min(Cash, Remaining);
            Paid += contribution;
            Cash -= contribution;
            if (Remaining == 0)
            {
                Next++;
                Paid = 0;
            }
            Notify();
            return true;
        }
    }
}
