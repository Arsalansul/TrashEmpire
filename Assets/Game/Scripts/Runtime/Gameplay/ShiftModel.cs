using System;

namespace TrashEmpire
{
    public enum Upgrade { Backpack, Crusher, Assistant, Conveyor, Park, Complete }

    // Zero keeps all pickups enabled for existing saves.
    [Flags]
    internal enum PickupBlock { None = 0, Plastic = 1, Cardboard = 2, Glass = 4, Paused = 8, Products = 16,
        Materials = Plastic | Cardboard | Glass | Products }

    internal enum Gear { Pack, Radius, Speed, Helper }

    public sealed class ShiftModel
    {
        internal float MusicGain { get; private set; } = 1;
        internal float EffectsGain { get; private set; } = 1;
        internal event Action VolumeChanged;
        internal void CommitVolume() => Notify();

        internal void SetVolume(float music, float effects)
        {
            MusicGain = UnityEngine.Mathf.Clamp01(music);
            EffectsGain = UnityEngine.Mathf.Clamp01(effects);
            VolumeChanged?.Invoke();
        }

        internal ShiftTutorial Tutorial { get; } = new();
        internal ResidentState Residents { get; set; } = new();
        internal bool Operational(int area) => !Residents.districts[area].EnterpriseDown;
        internal ShiftConfig Config { get; }
        internal ProjectProgress Projects { get; set; } = new();
        internal Development Development=new();
        internal int Bonus(Investment id)=>Development.Level(id)*Config.development.Gain(id);
        internal float Rate(Investment id)=>(id>=Investment.Collectors?CrewSpeed:PlantSpeed)*(1+Bonus(id)/100f);
        internal float RecoveryMultiplier => Projects.Built(Config.projects,0) ? 1f+(Config.projects.recoveryBonus+Bonus(Investment.Fountain))/100f : 1f;
        internal float HelperMultiplier => Projects.Built(Config.projects,2) ? 1f+(Config.projects.helperBonus+Bonus(Investment.Lights))/100f : 1f;
        internal int DeliveryPrice => Config.factory.cratePrice + (Projects.Built(Config.projects,1)
            ? UnityEngine.Mathf.RoundToInt(Config.factory.cratePrice*(Config.projects.deliveryBonus+Bonus(Investment.Garden))/100f) : 0);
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
        readonly Backpack bag = new();
        public Cargo Load => bag.Primary;
        internal Cargo LastAdded => bag.LastAdded;
        internal int Amount(Cargo kind) => bag[kind];
        internal bool Carries(Cargo kind) => bag[kind] > 0;
        internal bool Mixed => bag.Types > 1;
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
            _ => AutoPickup && (Blocked & PickupBlock.Products) == 0
        };

        // Temporary protection for an explicit output route. Never overwrite the saved pickup filters.
        internal Stop? ReservedOutput { get; set; }
        internal bool CanTakeProduct(Stop station,Cargo kind) =>
            (!ReservedOutput.HasValue || ReservedOutput==station) && AllowsPickup(kind) && CanCarry(kind);
        internal bool CanPickUp(Cargo kind) => !ReservedOutput.HasValue && AllowsPickup(kind) && CanCarry(kind);
        public bool Glass => Load == Cargo.Glass;
        internal bool CanCarry(Cargo kind) => bag.Fits(kind,Slots,BoxesPerSlot,Has(Upgrade.Backpack));
        internal void Add(Cargo kind)
        {
            if (!CanCarry(kind)) throw new InvalidOperationException("Incompatible cargo");
            bag.Add(kind);
            Notify();
        }
        internal void Remove(Cargo kind)
        {
            bag.Remove(kind);
            Notify();
        }
        internal BoostState Boosts=new();
        internal float PlantSpeed=>Boosts.plant>0 ? Config.store.plant : 1;
        internal float CrewSpeed=>Boosts.crew>0 ? Config.store.crew : 1;
        internal EconomyJournal Journal { get; set; }
        internal int Pay(int due,[System.Runtime.CompilerServices.CallerMemberName] string source="")
        {
            int amount = Math.Min(Cash, due);
            Cash -= amount;
            if(amount>0) Journal?.Record(this,source,-amount);
            return amount;
        }
        internal void ParkChanged() => Notify();
        internal void CollectGlass()
        {
            Add(Cargo.Glass);
        }

        public bool CarryingProduct => Load == Cargo.Flakes;
        public int Count => bag.Count;
        public int Cleaned { get; private set; }
        public int Total { get; }
        readonly int[] equipment = new int[4];
        internal int Level(Gear gear) => equipment[(int)gear];
        internal static ShiftConfig.EquipmentTier Tier(ShiftConfig config,int level) =>
            level > 0 && level <= config.equipment.Length ? config.equipment[level-1] : null;
        ShiftConfig.EquipmentTier Current(Gear gear) => Tier(Config,Level(gear));
        internal float Radius => Current(Gear.Radius)?.radius ?? Config.park.suctionRadius;
        internal float PullSpeed => Current(Gear.Speed)?.speed ?? Config.park.pullSpeed;
        internal float PickupInterval => Current(Gear.Speed)?.interval ?? Config.pickupInterval;
        internal int HelperSlots => Current(Gear.Helper)?.helperSlots ?? Config.assistantCapacity;
        internal bool BuyGear(Gear gear,int unlocked)
        {
            int level = Level(gear);
            var tier = Tier(Config,level+1);
            if (level>=unlocked || tier==null || tier.cost<=0 || Cash<tier.cost) return false;
            Pay(tier.cost);
            equipment[(int)gear]++;
            Notify();
            return true;
        }

        internal int Slots => Has(Upgrade.Backpack) ? (Current(Gear.Pack)?.slots ?? Config.backpackCapacity) : Config.startingCapacity;
        internal int BoxesPerSlot => MarketOpen ? Math.Max(1,Config.playground.boxesPerSlot) : 1;
        internal int CardboardCapacity => Slots*BoxesPerSlot;
        public int Capacity => !Mixed && Load==Cargo.Cardboard ? CardboardCapacity : Slots;
        internal int VisibleLoad => bag.Occupied(BoxesPerSlot);
        public bool Full => VisibleLoad >= Slots && Amount(Cargo.Cardboard) % BoxesPerSlot == 0;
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
            if (!assistant) bag.Add(Cargo.Bottle);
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
                    Journal?.Record(this,"conveyor",Line.Recipe.unitPrice);
                    Sold++;
                    changed = true;
                }
            }
            if (reserve || Line.Output == 0) delivery = 0;
            if (Operational(0)) changed |= Line.Advance(dt*Rate(Investment.Crusher));
            if (changed) Notify();
        }

        public bool Deposit()
        {
            if (!Operational(0) || !Has(Upgrade.Crusher) || !Carries(Cargo.Bottle) || !Line.Load()) return false;
            bag.Remove(Cargo.Bottle);
            Notify();
            return true;
        }

        public bool PickUpProduct()
        {
            if (Has(Upgrade.Conveyor) || !CanTakeProduct(Stop.Crusher,Cargo.Flakes) || !Line.Take()) return false;
            Add(Cargo.Flakes);
            return true;
        }

        internal void ContractIncome(int amount,[System.Runtime.CompilerServices.CallerMemberName] string source="")
        {
            Cash += amount;
            Journal?.Record(this,source,amount);
            Notify();
        }

        internal void SellAssistantBatch(int count, int? revenue = null)
        {
            if (count <= 0) return;
            Sold += count;
            int income=revenue ?? count * Config.salePrice;
            Cash += income;
            Journal?.Record(this,"crew",income);
            Notify();
        }

        internal bool PlaygroundOpen { get; set; }
        internal int RepairBlocksNeeded { get; set; }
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

        internal Cargo? SaleItem(Kiosk kiosk)
        {
            for (int i=0;i<Backpack.Kinds;i++)
            {
                var kind = (Cargo)i;
                if (kind == Cargo.Block && Amount(kind) <= RepairBlocksNeeded) continue;
                if (Carries(kind) && Buyer(kind)==kiosk) return kind;
            }
            return null;
        }

        internal void Sell(bool assistant, Kiosk kiosk)
        {
            var item = assistant ? Cargo.Bottle : SaleItem(kiosk);
            if (!item.HasValue) return;
            Sold++;
            if (!assistant && item.Value == Cargo.Flakes) Tutorial.Complete(Lessons.Recycling);
            int income=assistant ? Config.salePrice : Price(item.Value,kiosk);
            Cash += income;
            Journal?.Record(this,assistant?"crew":kiosk.ToString(),income);
            if (!assistant) bag.Remove(item.Value);
            Notify();
        }

        internal ShiftSnapshot Capture() => new()
        {
            equipment = (int[])equipment.Clone(),
            hasVolume = true, musicGain = MusicGain, effectsGain = EffectsGain,
            lessons = Tutorial.Progress,
            next = Next, cash = Cash, paid = Paid, completed = Completed, sold = Sold,
            blocked = Blocked, contents = bag.Capture(), cargo = Load, count = Count, glass = Glass, processed = CarryingProduct, elapsed = Elapsed, delivery = delivery,
            shiftFinished = Finished, resultsSeen = ResultsSeen, fullTimer = FullTimer,
            input = Line.Input, output = Line.Output, progress = Line.Progress
        };

        internal bool Compatible(ShiftSnapshot data) =>
            data.next >= Upgrade.Backpack && data.next <= Upgrade.Complete &&
            data.cash >= 0 && data.paid >= 0 && data.completed >= 0 &&
            data.completed <= Config.district.quests.Length &&
            Backpack.Valid(data,Config) &&
            data.input >= 0 && data.input <= Line.Recipe.inputCapacity &&
            data.output >= 0 && data.output <= Line.Capacity && data.progress is >= 0 and <= 1;

        internal void Restore(ShiftSnapshot data)
        {
            SetVolume(data.hasVolume ? data.musicGain : 1, data.hasVolume ? data.effectsGain : 1);
            Tutorial.Progress = data.lessons;
            Blocked = data.blocked;
            Next = data.next;
            Cash = data.cash;
            Paid = data.paid;
            Completed = data.completed;
            Sold = data.sold;
            for (int i=0;i<equipment.Length;i++)
                equipment[i] = data.equipment != null && i<data.equipment.Length && Tier(Config,data.equipment[i])!=null
                    ? data.equipment[i] : 0;
            bag.Restore(data);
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
                {
                    int reward=quests[Completed++].reward;
                    Cash += reward;
                    Journal?.Record(this,"quest",reward);
                }
            }
            Changed?.Invoke();
        }

        public bool Buy(Upgrade upgrade)
        {
            if (Next != upgrade || !Unlocked || (!Ready && (!CanBuild || Cash == 0))) return false;
            int contribution = Math.Min(Cash, Remaining);
            Paid += contribution;
            Cash -= contribution;
            Journal?.Record(this,upgrade.ToString(),-contribution);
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
