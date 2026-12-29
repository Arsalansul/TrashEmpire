using System;
using UnityEngine;
using VContainer.Unity;

namespace TrashEmpire
{
    internal enum Destination { Gather, Sell, Load, Pickup, Wait }

    internal sealed class ShiftLoop : IStartable, ITickable, IDisposable
    {
        Cargo? rejectedCargo;
        readonly GameText text;
        readonly ShiftFeedback feedback;
        readonly ShiftFinale finale;
        readonly DeliverySession delivery;
        readonly FactorySession factory;
        readonly MarketSession market;
        readonly ShiftAudio audio;
        readonly WorldAudio world;
        readonly CityShift scene;
        readonly ShiftSave save;
        readonly CityUpkeep upkeep;
        readonly PedestrianSystem pedestrians;
        readonly Func<int,bool> incidentReady;
        readonly ParkSession park;
        readonly Playground yard;
        readonly DistrictView district;
        readonly ConveyorView conveyor;
        readonly ShiftConfig config;
        readonly ShiftModel model;
        readonly BottleField field;
        readonly PlayerDriver player;
        readonly AssistantDriver assistant;
        readonly CollectorView avatar;
        readonly ProjectOpening opening;
        readonly CityNavigation navigation;
        readonly ShiftHud hud;
        readonly AirportView airport;
        readonly AirportOpening firstFlight;
        readonly SalvageSession salvage;
        readonly SalvageAnimation salvageAnimation;
        readonly IShiftInput input;
        float nextPickup, nextSale;

        DamageView damageView;
        readonly IGamePlatform platform;
        bool platformPaused;
        readonly StoreService store;
        readonly InterstitialPolicy interstitials;
        int openDistricts;
        bool districtOpened;
        int Districts => (market.Open ? (market.Clear ? 2 : 1) : 0) +
            (yard.State.salvageOpen ? 1 : 0) + (yard.State.airportOpen ? 1 : 0);

        void TryBreak(AdBreak point)
        {
            if(point==AdBreak.None || !store.ads.InterstitialsEnabled || hud.IsOpen || delivery.Driving || upkeep.Work>0 ||
                salvage.Busy || salvage.RewardPending || delivery.State.unclaimedBackhaul>0 ||
                input.InputDirection(hud.JoystickCenter,hud.JoystickRadius)!=Vector2.zero) return;
            interstitials.AtBreak(point);
        }
        [VContainer.Inject]
        public ShiftLoop(IGamePlatform platform,InterstitialPolicy interstitials,StoreService store,AirportView airport, AirportOpening firstFlight, SalvageSession salvage, SalvageAnimation salvageAnimation, WorldAudio world, CityNavigation navigation, ProjectOpening opening, PedestrianSystem pedestrians, CityUpkeep upkeep, GameText text, ShiftFeedback feedback, ShiftFinale finale, DeliverySession delivery, FactorySession factory, MarketSession market, ShiftAudio audio, Playground yard, ParkSession park, ShiftSave save, DistrictView district, ConveyorView conveyor, CityShift scene, ShiftConfig config, ShiftModel model, BottleField field,
            PlayerDriver player, AssistantDriver assistant, CollectorView avatar, ShiftHud hud, IShiftInput input)
        {
            this.platform=platform;
            this.interstitials=interstitials;
            this.store=store;
            this.airport=airport;
            this.firstFlight=firstFlight;
            this.salvage=salvage;
            this.salvageAnimation=salvageAnimation;
            this.world = world;
            this.navigation = navigation;
            this.opening = opening;
            this.pedestrians = pedestrians;
            incidentReady = pedestrians.BeginVandalism;
            this.upkeep = upkeep;
            this.text = text;
            this.feedback = feedback;
            this.finale = finale;
            this.delivery = delivery;
            this.factory = factory;
            this.market = market;
            this.audio = audio;
            this.scene = scene;
            this.park = park;
            this.yard = yard;
            this.save = save;
            this.district = district;
            this.conveyor = conveyor;
            this.config = config;
            this.model = model;
            this.field = field;
            this.player = player;
            this.assistant = assistant;
            this.avatar = avatar;
            this.hud = hud;
            this.input = input;
        }

        public void Start()
        {
            save.Start();
            damageView=new DamageView(scene,upkeep,yard,factory);
            store.payments.Recover(store);
            conveyor.Initialize(model.Line, scene.bottlePrefab);
            audio.Remember();
            feedback.Remember();
            text.Changed += feedback.Translate;
            model.Changed += feedback.OnChanged;
            model.Changed += audio.OnChanged;
            openDistricts=Districts;
            model.Changed += Refresh;
            Refresh();
        }

        void Refresh()
        {
            int current=Districts;
            districtOpened|=current>openDistricts;
            openDistricts=current;
            district.Refresh(model);
            park.Refresh();
            yard.Refresh();
            market.Refresh();
            factory.Refresh();
            delivery.Refresh();
            scene.line.SetActive(model.Has(Upgrade.Crusher));
            scene.helper.gameObject.SetActive(model.Has(Upgrade.Assistant));
            scene.park.SetActive(model.Has(Upgrade.Park));
            scene.barrier.SetActive(!scene.park.activeSelf);
            avatar.SetLoad(model);
            avatar.SetSalvage(yard.State,scene);
            park.SetHandsBusy(upkeep.Work>0 || yard.State.scrapStep!=0);
            conveyor.Draw(model.DeliveryProgress);
            hud.Refresh();
        }

        public void Dispose()
        {
            if(platformPaused) AudioListener.pause=false;
            damageView?.Dispose();
            text.Changed -= feedback.Translate;
            model.Changed -= feedback.OnChanged;
            model.Changed -= audio.OnChanged;
            model.Changed -= Refresh;
        }

        bool Near(Vector3 point, float radius)
        {
            var d = scene.worker.position - point;
            return d.x * d.x + d.z * d.z < radius * radius;
        }

        public void Tick()
        {
            bool playing = AdvanceShift();
            damageView.Tick(Time.time);
            world.Tick(playing);
        }

        bool AdvanceShift()
        {
            if(!save.Suspended) platform.Poll();
            if(store.ads.Busy){ store.ads.Tick(); player.CancelDrag(); return false; }
            bool pause=platform.Paused || store.payments.Busy;
            if(platformPaused!=pause){
                platformPaused=pause;
                AudioListener.pause=pause;
                if(pause) save.Flush();
            }
            if (save.Suspended || pause){ player.CancelDrag(); return false; }
            hud.UpdateRequests();
            audio.UpdateMenu(hud.IsOpen);
            if (opening.Tick(Time.deltaTime,input.PausePressed))
            {
                player.CancelDrag();
                hud.Play.gameObject.SetActive(!opening.Playing);
                if(!opening.Playing && !input.PausePressed) TryBreak(AdBreak.Project);
                save.Tick(Time.deltaTime);
                return false;
            }
            if (!hud.IsOpen && firstFlight.Tick(Time.deltaTime,input.PausePressed)) return false;
            if (!hud.IsOpen && finale.Tick(Time.deltaTime)) return false;
            if (input.PausePressed) hud.TogglePause();
            if (hud.IsOpen) { player.CancelDrag(); save.Tick(0); return false; }
            var point=hud.TakeBreak();
            if(districtOpened){
                districtOpened=false;
                point=AdBreak.District;
            }
            TryBreak(point);
            if(store.ads.Busy) return false;
            model.Boosts.Tick(Time.deltaTime);
            yard.State.journal.Advance(Time.deltaTime,model,yard,park);
            upkeep.Tick(Time.deltaTime, delivery.Driving, incidentReady, field);
            float work=delivery.Driving ? 0 : upkeep.Work;
            salvage.Tick(Time.deltaTime);
            salvageAnimation.Tick(Time.deltaTime);
            airport.Tick(Time.deltaTime);
            avatar.Repair(salvage.Stripping ? salvage.Elapsed : work, salvage.Busy);
            park.SetHandsBusy(work>0 || yard.State.scrapStep!=0);
            pedestrians.Tick(Time.deltaTime);
            hud.UpdateDistricts();
            if (hud.IsOpen) return false;
            feedback.Tick(Time.deltaTime);
            field.Tick(Time.deltaTime);
            park.Tick(Time.deltaTime);
            if (delivery.Driving)
            {
                navigation.EndRoute();
                var next = delivery.Drive(Time.deltaTime,hud.JoystickCenter,hud.JoystickRadius);
                factory.Tick(Time.deltaTime);
                yard.Tick(Time.deltaTime);
                model.AdvanceProduction(Time.deltaTime,yard.Reserve);
                if (scene.helper.gameObject.activeSelf) assistant.Tick(Time.deltaTime);
                audio.UpdateMusic();
                hud.Track(delivery.Stick,next,Destination.Wait,delivery.Hint);
                if(!delivery.Driving && !delivery.State.backhaul) TryBreak(AdBreak.Delivery);
                save.Tick(Time.deltaTime);
                return !store.ads.Busy;
            }
            if(salvage.Busy) player.CancelDrag();
            else player.Tick(Time.deltaTime, hud.JoystickCenter, hud.JoystickRadius);
            delivery.Load(Time.deltaTime);
            audio.UpdateMusic();
            yard.Tick(Time.deltaTime);
            if (factory.Tick(Time.deltaTime) || market.Tick(Time.deltaTime)) avatar.Pickup();
            model.AdvanceProduction(Time.deltaTime, yard.Reserve);
            if (model.Line.Running || model.DeliveryProgress > 0) conveyor.Draw(model.DeliveryProgress);
            bool loading = scene.line.activeSelf && Near(scene.crusher, config.crusherRadius);
            bool pickup = scene.line.activeSelf && !model.Has(Upgrade.Conveyor) && Near(conveyor.transform.TransformPoint(conveyor.pickup), config.crusherRadius);
            bool selling = Near(scene.sale, config.saleRadius);
            if (!market.Inside && !yard.Inside && !pickup && !loading && !selling) TryCollect();
            if (!selling && !loading && !pickup && !model.Full && Time.time >= nextPickup && upkeep.TryCollect(field))
            {
                avatar.Pickup();
                nextPickup = Time.time + model.PickupInterval;
            }
            if (Time.time >= nextSale)
            {
                if (selling && model.Count > 0) model.Sell(false);
                else if (loading) model.Deposit();
                else if (pickup && model.PickUpProduct()) avatar.Pickup();
                if (selling || loading || pickup) nextSale = Time.time + config.saleInterval;
            }
            if (model.Next == Upgrade.Park && Near(scene.gate, config.gateRadius)) model.Buy(Upgrade.Park);
            if (scene.helper.gameObject.activeSelf) assistant.Tick(Time.deltaTime);
            Guide(selling, loading, pickup);
            save.Tick(Time.deltaTime);
            return true;
        }

        void TryCollect()
        {
            if (model.Full || Time.time < nextPickup) return;
            if (park.Open && park.Inside)
            {
                if (park.TryCollect(Time.deltaTime))
                {
                    avatar.Pickup();
                    nextPickup = Time.time + model.PickupInterval;
                }
                return;
            }
            if (!model.CanPickUp(Cargo.Bottle) || park.Open && !park.Running && !model.Full && Near(scene.gate, config.gateRadius)) return;
            var item = field.Nearest(scene.worker.position, park.Open && park.Vacuum ? model.Radius : config.pickupRadius, streetOnly:true);
            if (!item) return;
            model.Collect(field.Take(item), false);
            avatar.Pickup();
            nextPickup = Time.time + model.PickupInterval;
        }

        Destination ChooseDestination(bool selling, bool loading, bool pickup, bool hasItem)
        {
            var line = model.Line;
            if (model.Count == 0)
            {
                if (model.Has(Upgrade.Conveyor)) return Destination.Gather;
                if (line.Output > 0) return Destination.Pickup;
                return line.Running ? Destination.Wait : Destination.Gather;
            }
            if (selling || model.Load >= Cargo.Cardboard || model.Glass || park.Running && park.Inside && !model.Full) return Destination.Sell;
            if (park.Open && !park.Running && model.CanPickUp(Cargo.Bottle) && !model.CarryingProduct && !loading) return Destination.Gather;
            if (model.CarryingProduct)
                return pickup && !model.Full && line.Output > 0 ? Destination.Pickup : Destination.Sell;

            bool canProcess = model.Operational(0) && scene.line.activeSelf && line.CanLoad;
            if (canProcess && loading)
                return Destination.Load;
            if (loading && line.Running) return Destination.Wait;
            if (model.CanPickUp(Cargo.Bottle) && hasItem) return Destination.Gather;
            return canProcess ? Destination.Load : Destination.Sell;
        }

        void GuideSale(bool residential, Destination goal, ref Vector3 target, ref string hint)
        {
            if (model.Count == 0 || rejectedCargo != model.Load) rejectedCargo = null;
            if (model.Count == 0) return;
            var p = config.playground;
            Kiosk? counter = residential ? Kiosk.Residential :
                yard.Inside && Near(p.origin+p.sale,p.radius) ? Kiosk.Playground :
                market.Inside && Near(scene.marketSale.position,config.marketSaleRadius) ? Kiosk.Market : null;
            if (counter.HasValue && model.SaleItem(counter.Value).HasValue) return;
            if (counter.HasValue) rejectedCargo = model.Load;
            if (model.Carries(Cargo.Crate))
            {
                if (!delivery.Loading)
                {
                    hint = "trade.accept";
                    target = config.delivery.boarding;
                }
                return;
            }
            bool saleGoal = hint is "yard.sell" or "trade.sell" or "park.sell" ||
                goal == Destination.Sell && (hint == null || hint == "task.return");
            if (!counter.HasValue && !rejectedCargo.HasValue && !saleGoal) return;
            if (delivery.Loading && delivery.Ready && !counter.HasValue) return;
            switch (model.Buyer(model.Load))
            {
                case Kiosk.Market:
                    target = scene.marketSale.position;
                    hint = "trade.toMarket";
                    break;
                case Kiosk.Playground:
                    target = p.origin+p.sale;
                    hint = "trade.toYard";
                    break;
                default:
                    target = scene.sale;
                    hint = "trade.toTown";
                    break;
            }
        }

        Vector3 ThroughPassages(Vector3 target)
        {
            var at = scene.worker.position;
            if(config.salvage.Inside(at)) return target;
            var p = config.playground;
            float east = p.origin.x+p.halfSize.x;
            if (at.z >= config.passageStart && target.z <= config.passageStart)
                return new Vector3(0,0,at.z > config.passageEnd ? config.passageEnd :
                    config.passageStart-config.passageHalfWidth);
            if (yard.Inside && target.x > east && !config.industry.Inside(target,p))
                return new Vector3(-config.halfWidth+config.passageHalfWidth,0,p.origin.z);
            if (at.x >= east && target.x < east && !config.industry.Inside(target,p))
                return new Vector3(at.x > -config.halfWidth ? -config.halfWidth : east-1,0,p.origin.z);
            if (at.z < config.passageEnd && target.z >= config.passageEnd)
                return new Vector3(0,0,at.z < config.passageStart ? config.passageStart : config.marketTarget);
            return target;
        }

        void Guide(bool selling, bool loading, bool pickup)
        {
            var item = field.Nearest(scene.worker.position, streetOnly: model.Cleaned < model.Total) ?? field.Nearest(scene.worker.position);
            var goal = ChooseDestination(selling, loading, pickup, item != null);
            var target = goal switch
            {
                Destination.Pickup or Destination.Wait => conveyor.transform.TransformPoint(conveyor.pickup),
                Destination.Load => scene.crusher,
                Destination.Sell => scene.sale,
                _ => item ? item.position : scene.worker.position
            };
            if (park.Open && goal == Destination.Gather)
                target = park.Running && !park.Inside ? new Vector3(0, 0, config.marketTarget) : park.Target();
            if (model.Ready && model.Next == Upgrade.Park && model.Count == 0) target = scene.gate;
            string hint = null;
            if (park.Open && !park.Running && model.Full && park.Inside && model.Load == Cargo.Bottle)
            {
                hint = "learn.exit";
                target = scene.gate;
            }
            if (yard.Active && (yard.Inside || model.Count == 0 && !yard.Finished))
            {
                target = yard.Guide(out hint);
                if (!yard.Finished && yard.CanRoute && yard.State.mode == PlasticMode.Sell &&
                    model.Count == 0 && yard.State.blocks + yard.State.bales == 0 &&
                    yard.State.MissingPlastic(config.playground, model) > 0)
                {
                    hint = "route.switch";
                    target = scene.crusher;
                }
                else if (!yard.Inside && yard.Reserve && model.Line.Input + model.Line.Output == 0)
                {
                    hint = item ? "learn.bottles" : "yard.plastic";
                    target = item ? item.position : scene.crusher;
                }
            }
            if (market.Open && (market.Inside || !market.Clear && model.Count == 0))
                target = market.Guide(out hint);
            if (factory.Open)
                factory.Guide(ref target, ref hint, item);
            delivery.Guide(ref target, ref hint);
            if (model.Count > 0 && !market.Inside && !yard.Inside && hint is not ("trip.load" or "trip.board"))
            {
                if (model.Load == Cargo.Cardboard && yard.Built)
                {
                    hint = "yard.feed";
                    target = yard.InIndustry ? config.playground.origin+config.playground.intake : new Vector3(-config.halfWidth,0,config.playground.origin.z);
                }
                else if (model.Load == Cargo.Cardboard || (model.Glass && !factory.Sorting))
                {
                    hint = "yard.sell";
                    target = scene.sale;
                }
            }
            if (!model.Operational(0) && (loading || hint=="yard.plastic" || hint=="route.switch"))
            {
                hint = "civic.fix0";
                target = scene.crusher;
            }
            else if (!model.Operational(2) && (hint=="yard.feed" || hint=="yard.go"))
            {
                hint = "civic.fix2";
                target = upkeep.Site(2);
            }
            if (!model.Operational(4) && (yard.InIndustry || hint=="works.insert" || hint=="works.feed"))
            {
                hint = "civic.fix4";
                target = upkeep.Site(4);
            }
            if (upkeep.Target >= 0)
            {
                target = upkeep.Site(upkeep.Target);
                hint = upkeep.RepairHint(upkeep.Target);
            }
            if (upkeep.Target < 0) GuideSale(selling,goal,ref target,ref hint);
            if (upkeep.Target < 0 && !delivery.Driving && !market.Open && yard.Repairing)
            {
                yard.GuideRepair(scene.crusher,item,ref target,ref hint);
                if (!model.Operational(2) && hint is not ("yard.fit" or "yard.takeBlock"))
                {
                    target = upkeep.Site(2);
                    hint = "civic.fix2";
                }
                else if (!model.Operational(0) && hint is ("yard.plastic" or "route.switch" or "learn.bottles"))
                {
                    target = scene.crusher;
                    hint = "civic.fix0";
                }
            }
            if (!delivery.Driving && upkeep.Target<0){
                if(!market.Open) yard.GuideCleanup(ref target,ref hint);
                upkeep.GuideLitter(ref target,ref hint);
            }
            navigation.Guide(ref target,ref hint);
            if (park.Inside && (target.z < -config.park.halfSize.y ||
                target.x < -config.park.halfSize.x && target.z <= config.park.halfSize.y))
                target = scene.gate;
            target = ThroughPassages(target);
            bool output = model.ReservedOutput.HasValue || hint is "yard.take" or "yard.takeBlock" or "works.pick" or "works.take" ||
                hint == null && goal == Destination.Pickup;
            if (output && !model.AllowsPickup(Cargo.Flakes))
                hint = model.AutoPickup ? "pickup.needProducts" : "pickup.resume";
            else if (model.Count == 0 || hint=="yard.collect")
            {
                Cargo? required = hint switch
                {
                    "yard.collect" or "trade.collect" => Cargo.Cardboard,
                    "learn.bottles" => Cargo.Bottle,
                    "park.glass" => Cargo.Glass,
                    null when goal == Destination.Gather && park.Running && park.Inside => Cargo.Glass,
                    null when goal == Destination.Gather && !model.Ready &&
                        (!park.Open || !park.Running && park.Clean < park.Total) => Cargo.Bottle,
                    _ => null
                };
                if (required.HasValue && !model.AllowsPickup(required.Value))
                    hint = !model.AutoPickup ? "pickup.resume" :
                        required == Cargo.Bottle ? "pickup.needPlastic" :
                        required == Cargo.Glass ? "pickup.needGlass" : "pickup.needBox";
            }
            if (yard.Finished) target = config.industry.Guide(scene.worker.position,target,config);
            hud.Track(player.Stick, target, goal, hint);
        }
    }
}
