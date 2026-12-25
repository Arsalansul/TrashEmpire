using System;

namespace TrashEmpire
{
    internal enum Product { Pack, Crusher, Assistant, Conveyor, Park, Press, Loader, Sorter, Worker, Mold }

    internal readonly struct Offer
    {
        public readonly Product Id;
        public readonly int Cost, Paid;
        public readonly string Requirement;
        public bool Owned => Paid >= Cost;
        public bool Open => !Owned && Requirement == null;
        public bool Team => Id is Product.Assistant or Product.Loader or Product.Worker;
        public int Due => Math.Max(0,Cost-Paid);
        public bool CanPay(int cash) => Open && cash > 0 &&
            (Id is not (Product.Pack or Product.Assistant) || cash >= Due);

        public Offer(Product id,int cost,int paid,string requirement)
        {
            Id=id;
            Cost=cost;
            Paid=paid;
            Requirement=paid>=cost ? null : requirement;
        }
    }

    // Prices and contributions stay in their original gameplay sessions.
    internal sealed class UpgradeCatalog
    {
        readonly ShiftModel model;
        readonly Playground yard;
        readonly FactorySession factory;
        public static readonly Product[] Products = (Product[])Enum.GetValues(typeof(Product));

        public UpgradeCatalog(ShiftModel model, Playground yard, FactorySession factory)
        {
            this.model=model;
            this.yard=yard;
            this.factory=factory;
        }

        public int UnlockedGear => yard.State.salvageOpen ? 3 : factory.Molding ? 2 :
            yard.State.installed>=model.Config.playground.seats ? 1 : 0;

        public bool PurchaseGear(Gear gear) => model.BuyGear(gear,UnlockedGear);

        public Offer Get(Product id)
        {
            var c=model.Config;
            if (id<=Product.Park)
            {
                var upgrade=id switch
                {
                    Product.Pack=>Upgrade.Backpack, Product.Crusher=>Upgrade.Crusher,
                    Product.Assistant=>Upgrade.Assistant, Product.Conveyor=>Upgrade.Conveyor,
                    _=>Upgrade.Park
                };
                int cost=model.Price(upgrade);
                int paid=model.Has(upgrade) ? cost : model.Next==upgrade ? model.Paid : 0;
                string requirement=model.Next==upgrade ? model.Unlocked ? null : "task.clean" : id switch
                {
                    Product.Crusher=>"task.bag", Product.Assistant=>"task.crusher",
                    Product.Conveyor=>"task.assistant", Product.Park=>"task.conveyor", _=>null
                };
                return new Offer(id,cost,paid,requirement);
            }

            var p=c.playground;
            var f=c.factory;
            var state=factory.State;
            return id switch
            {
                Product.Press=>new(id,p.pressCost,yard.State.paid,!yard.Active ? "catalog.start" :
                    !yard.EntryClear ? "catalog.entry" : null),
                Product.Loader=>new(id,p.loaderCost,yard.State.hired,!yard.Built ? "catalog.press" : null),
                Product.Sorter=>new(id,f.sortingCost,state.sortingPaid,!yard.Finished ? "yard.finish" :
                    !factory.Open ? "catalog.clear" : null),
                Product.Worker=>new(id,f.workerCost,state.workerPaid,!factory.Sorting ? "catalog.sort" : null),
                Product.Mold=>new(id,f.moldCost,state.moldPaid,!factory.Hired ? "catalog.worker" : null),
                _=>throw new ArgumentOutOfRangeException(nameof(id))
            };
        }

        public Offer? Next()
        {
            foreach(var id in Products)
            {
                var offer=Get(id);
                if (!offer.Owned) return offer;
            }
            return null;
        }

        public void Purchase(Product id)
        {
            if (!Get(id).CanPay(model.Cash)) return;
            switch(id)
            {
                case Product.Park: return; // Only the gate accepts park payments.
                case Product.Press: case Product.Loader: yard.Buy(id==Product.Loader); break;
                case Product.Sorter: case Product.Worker: case Product.Mold: factory.Buy(id==Product.Worker); break;
                default: model.Buy(model.Next); break;
            }
        }
    }
}
