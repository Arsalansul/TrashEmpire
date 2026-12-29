using UnityEngine;

namespace TrashEmpire
{
    internal enum Stop { Plastic, Crusher, Fountain, Paper, Press, Glass, Dock, Sorter, Molder, Depot, Carousel, Festival }

    internal sealed class CityNavigation
    {
        internal sealed class Place
        {
            public readonly Stop Id;
            public readonly string Name;
            public readonly Vector3 At;
            public readonly float Radius;
            public readonly int Area;
            public readonly Cargo[] Goods;
            public readonly Kiosk? Counter;

            public Place(Stop id, Vector3 at, float radius, int area, Kiosk? counter, params Cargo[] goods)
            {
                Id=id; Name="nav."+id; At=at; Radius=radius; Area=area; Goods=goods; Counter=counter;
            }
        }

        readonly CityShift city;
        readonly ShiftModel model;
        readonly CityUpkeep upkeep;
        readonly Playground yard;
        readonly FactorySession factory;
        readonly DeliverySession delivery;
        public readonly Place[] Places;
        public Place Selected { get; private set; }
        Vector3 selectedPoint;
        readonly ConveyorView conveyor;
        public int InstalledSeats => yard.State.installed;
        public int SeatsLeft => yard.SeatsLeft;
        public int BoxesLeft => yard.BoxesLeft;
        public bool DancingFountain => yard.State.projects.Built(model.Config.projects,0) && !model.Residents.districts[1].broken;
        public Vector3 Player => delivery.Driving ? delivery.Position : city.worker.position;
        public bool Driving => delivery.Driving;

        public CityNavigation(CityShift city,ShiftModel model,CityUpkeep upkeep,Playground yard,
            FactorySession factory,DeliverySession delivery)
        {
            this.city=city;
            conveyor=city.line ? city.line.GetComponent<ConveyorView>() : null;
            this.model=model;
            this.upkeep=upkeep;
            this.yard=yard;
            this.factory=factory;
            this.delivery=delivery;
            var c=city.config;
            var p=c.playground;
            var f=c.factory;
            Place Shop(Stop id,Vector3 at,float radius,Kiosk kiosk) =>
                new(id,at,radius,-1,kiosk,System.Array.FindAll((Cargo[])System.Enum.GetValues(typeof(Cargo)),
                    item=>c.trade.Destination(item)==kiosk));
            Places=new Place[]
            {
                Shop(Stop.Plastic,city.sale,c.saleRadius,Kiosk.Residential),
                new(Stop.Crusher,city.crusher,c.crusherRadius,0,null,Cargo.Bottle,Cargo.Flakes),
                new(Stop.Fountain,upkeep.Site(1),c.park.valveRadius,1,null),
                Shop(Stop.Paper,p.origin+p.sale,p.radius,Kiosk.Playground),
                new(Stop.Press,p.origin+p.intake,p.radius,2,null,Cargo.Cardboard,Cargo.Bale),
                Shop(Stop.Glass,city.marketSale.position,c.marketSaleRadius,Kiosk.Market),
                new(Stop.Dock,upkeep.FacilitySite(3),c.residents.repairRadius,3,null,Cargo.Crate),
                new(Stop.Sorter,f.sortingPosition+f.intake,f.radius,4,null,Cargo.Glass,Cargo.SortedGlass),
                new(Stop.Molder,f.moldingPosition+f.intake,f.radius,4,null,Cargo.Block,Cargo.Crate),
                new(Stop.Depot,c.delivery.boarding,c.delivery.dockRadius,-1,null,Cargo.Crate),
                new(Stop.Carousel,p.origin+p.repair,p.radius,2,null,Cargo.Block),
                new(Stop.Festival,upkeep.AmenitySite(3),c.residents.repairRadius,3,null)
            };
        }

        public string Locked(Place p) => p.Id switch
        {
            Stop.Festival when !upkeep.Festival => "civic.startFestival",
            Stop.Crusher when !model.Has(Upgrade.Crusher) => "nav.buyCrusher",
            Stop.Fountain when !model.Has(Upgrade.Park) => "nav.openPark",
            Stop.Paper or Stop.Press or Stop.Carousel when !yard.Active => "nav.startPark",
            Stop.Press when !yard.Built => "nav.buyPress",
            Stop.Glass or Stop.Dock or Stop.Sorter or Stop.Molder or Stop.Depot when !yard.Finished => "trade.locked",
            Stop.Sorter when !factory.Sorting => factory.Open ? "nav.buySorter" : "order.clear",
            Stop.Molder or Stop.Depot when !delivery.Available => factory.Open ? "order.mold" : "order.clear",
            _ => null
        };

        public bool Broken(Place p) => p.Id is Stop.Carousel or Stop.Festival
            ? model.Residents.districts[p.Area].AmenityDown
            : p.Area>=0 && !model.Operational(p.Area);
        bool parkGate;
        bool? eastRoute;
        public bool EastReachable => yard.Finished;
        public bool EastOpen(bool airport) => airport ? yard.State.airportOpen : yard.State.salvageOpen;
        public Vector3 EastCenter(bool airport) => airport ? city.config.salvage.Air(0,0) : city.config.salvage.Yard(0,0);

        public void GuideEast(bool airport)
        {
            if (Driving || !EastReachable) return;
            Choose(null);
            eastRoute=airport;
        }
        public void GuideToPark()
        {
            Choose(null);
            parkGate=model.Next==Upgrade.Park && model.Unlocked;
        }

        public void EndRoute()
        {
            eastRoute=null;
            parkGate=false;
            Selected=null;
            model.ReservedOutput=null;
        }

        public void Choose(Place p)
        {
            if (Driving || p!=null && Locked(p)!=null) return;
            parkGate=false;
            eastRoute=null;
            upkeep.TrackLitter(-1);
            Selected=p;
            if (p!=null) selectedPoint=Broken(p) ? p.At : Interaction(p);
            model.ReservedOutput=p!=null && selectedPoint!=p.At ? p.Id : null;
            if (upkeep.Target>=0 && upkeep.Work==0) upkeep.Select(-1);
        }

        public void Guide(ref Vector3 target,ref string hint)
        {
            if(eastRoute.HasValue)
            {
                var plan=city.config.salvage;
                bool airport=eastRoute.Value;
                bool inside=plan.Inside(Player);
                bool atAirport=plan.AtAirport(Player);
                bool arrived=airport ? atAirport : inside && Player.z>=plan.YardEdge && Player.x>=plan.salvageCenter.x-plan.salvageHalf.x;
                if(Driving || upkeep.Target>=0 || arrived)
                    eastRoute=null;
                else
                {
                    hint=airport ? "scrap.airport" : "scrap.yard";
                    if(!inside)
                        target=plan.Entry+Vector3.right*plan.passage;
                    else if(Player.x<plan.salvageCenter.x-plan.salvageHalf.x)
                        target=plan.Yard(-plan.salvageHalf.x+plan.passage,0);
                    else if(!airport)
                        target=plan.YardDoor;
                    else
                        target=plan.AirDoor;
                    return;
                }
            }
            if (parkGate)
            {
                if (Driving || upkeep.Target>=0 || model.Next!=Upgrade.Park ||
                    (city.gate-Player).sqrMagnitude<=city.config.gateRadius*city.config.gateRadius)
                    parkGate=false;
                else
                {
                    target=city.gate;
                    hint="nav.parkGate";
                    return;
                }
            }
            var p=Selected;
            if (p==null) return;
            if (Driving || upkeep.Target>=0 || Locked(p)!=null) { EndRoute(); return; }
            bool broken=Broken(p);
            var goal=broken ? upkeep.Site(p.Area) : selectedPoint;
            float radius=broken ? upkeep.Plan.repairRadius : p.Radius;
            if ((goal-Player).sqrMagnitude<radius*radius) { EndRoute(); return; }
            target=goal;
            hint=broken ? upkeep.RepairHint(p.Area) : p.Name;
        }

        public Vector3 Interaction(Place p)
        {
            if (Broken(p)) return upkeep.Site(p.Area);
            var c=city.config;
            var f=c.factory;
            return p.Id switch
            {
                Stop.Crusher when model.Carries(Cargo.Bottle) && model.Line.CanLoad => p.At,
                Stop.Press when model.Carries(Cargo.Cardboard) => p.At,
                Stop.Sorter when model.Carries(Cargo.Glass) && factory.State.glass < f.capacity => p.At,
                Stop.Molder when model.Carries(Cargo.Block) && factory.State.blocks < Mathf.Max(f.capacity,f.blocksPerCrate) => p.At,
                Stop.Crusher when conveyor && !model.Has(Upgrade.Conveyor) && model.Line.Output>0 &&
                    model.CanCarry(Cargo.Flakes) => conveyor.transform.TransformPoint(conveyor.pickup),
                Stop.Press when yard.State.blocks>0 && model.CanCarry(Cargo.Block) ||
                    yard.State.bales>0 && model.CanCarry(Cargo.Bale) => c.playground.origin+c.playground.output,
                Stop.Sorter when factory.State.sorted>0 && model.CanCarry(Cargo.SortedGlass)
                    => f.sortingPosition+f.output,
                Stop.Molder when factory.State.crates>0 && model.CanCarry(Cargo.Crate)
                    => f.moldingPosition+f.output,
                _ => p.At
            };
        }

        public string Action(Place p)
        {
            if (Broken(p)) return "nav.repair";
            if (Interaction(p)!=p.At) return model.AllowsPickup(Cargo.Flakes) ? "nav.take" : "pickup.products";
            if (p.Counter.HasValue)
                return model.SaleItem(p.Counter.Value).HasValue ? "nav.sell" : null;
            var f=city.config.factory;
            return p.Id switch
            {
                Stop.Crusher when model.Carries(Cargo.Bottle) && model.Line.CanLoad => "nav.crush",
                Stop.Press when model.Carries(Cargo.Cardboard) => "nav.press",
                Stop.Sorter when model.Carries(Cargo.Glass) && factory.State.glass<f.capacity => "nav.sort",
                Stop.Molder when model.Carries(Cargo.Block) &&
                    factory.State.blocks<Mathf.Max(f.capacity,f.blocksPerCrate) => "nav.mold",
                Stop.Depot when !delivery.Loading => "trip.accept",
                Stop.Depot when delivery.Ready => "trip.start",
                Stop.Depot when factory.State.crates>0 || model.Carries(Cargo.Crate) => "nav.load",
                Stop.Carousel when model.Carries(Cargo.Block) &&
                    SeatsLeft>0 => "yard.fit",
                _ => null
            };
        }
    }
}
