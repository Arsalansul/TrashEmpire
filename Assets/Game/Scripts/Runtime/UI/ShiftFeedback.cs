using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    // Reuse one set of effects for the whole shift, including rapid sales and vacuum pickups.
    internal sealed class ShiftFeedback
    {
        readonly CityUpkeep upkeep;
        readonly IGameAudio audio;
        readonly bool[] broken, ruined;
        int orders;
        readonly ConveyorView conveyor;
        readonly DistrictView district;
        readonly ShiftHud hud;
        readonly ShiftModel model;
        readonly CityShift city;
        readonly Playground yard;
        readonly FactorySession factory;
        readonly MarketSession market;
        readonly ParkSession park;
        readonly DeliverySession delivery;
        readonly GameText text;
        readonly FeedbackPlan plan;
        readonly ProductionReadout readout;
        readonly Text amount, pickup, message;
        readonly Vector2 amountOrigin;
        readonly RectTransform coin;
        readonly RectTransform tradeInfo;
        readonly Text kioskLabel, dockLabel;
        (bool available, int loaded, Trip phase, bool yard, bool clear)? marketStatus;
        float coinTime;
        Vector3 coinOrigin;
        readonly RectTransform notice;
        readonly CanvasGroup fade;
        float cashTime, pickupTime, noticeTime, buildTime;
        int income, collected;
        Transform building;
        Vector3 scale;
        (int cash,int count,int sold,int quests,int seats,int cleared,Upgrade next,bool fountain,bool ride,
            bool press,bool loader,bool sorting,bool hired,bool molding,bool vacuum,bool market) last;

        [VContainer.Inject]
        public ShiftFeedback(CityUpkeep upkeep, IGameAudio audio, ConveyorView conveyor, DistrictView district, ShiftHud hud, HudFactory ui, ShiftModel model, CityShift city, Playground yard,
            FactorySession factory, MarketSession market, ParkSession park, DeliverySession delivery, GameText text)
        {
            this.upkeep = upkeep;
            this.audio = audio;
            broken = new bool[model.Residents.districts.Length];
            ruined = new bool[broken.Length];
            this.conveyor = conveyor;
            this.district = district;
            this.hud = hud;
            this.model = model;
            this.city = city;
            this.yard = yard;
            this.factory = factory;
            this.market = market;
            this.park = park;
            this.delivery = delivery;
            this.text = text;
            plan = model.Config.feedback;
            readout = new ProductionReadout(ui,hud.Play,text,yard,model);
            tradeInfo = ui.Icon(hud.Play, UiId.ShiftFeedback_TradeInfo).rectTransform;
            kioskLabel = ui.Label(tradeInfo, UiId.ShiftFeedback_KioskLabel, "");
            kioskLabel.color = HudFactory.Pine;
            dockLabel = ui.Label(tradeInfo, UiId.ShiftFeedback_DockLabel, "");
            dockLabel.color = HudFactory.Ochre;
            tradeInfo.gameObject.SetActive(false);
            amount = ui.Label(hud.Money, UiId.ShiftFeedback_Amount, "");
            coin = ui.Icon(hud.Play, UiId.ShiftFeedback_Coin).rectTransform;
            coin.gameObject.SetActive(false);
            amountOrigin = amount.rectTransform.anchoredPosition;
            amount.color = new Color32(255,231,82,255);
            pickup = ui.Label(hud.Pack, UiId.ShiftFeedback_Pickup, "");
            pickup.color = new Color32(188,255,110,255);
            notice = ui.Icon(hud.Play, UiId.ShiftFeedback_Notice).rectTransform;
            message = ui.Label(notice, UiId.ShiftFeedback_Message, "");
            message.color = HudFactory.Pine;
            fade = notice.GetComponent<CanvasGroup>();
            fade.alpha = 0;
            fade.blocksRaycasts = false;
            hud.GroupAnimatedFeedback(coin, notice);
            amount.enabled = pickup.enabled = false;
        }

        public void Remember()
        {
            orders = delivery.State.completed;
            for (int i=0;i<broken.Length;i++){
                broken[i] = model.Residents.districts[i].broken;
                ruined[i] = model.Residents.districts[i].ruined;
            }
            last = (model.Cash,model.Count,model.Sold,model.Completed,yard.State.installed,model.Cleaned,model.Next,
                park.Running,yard.Finished,yard.Built,yard.Hired,factory.Sorting,factory.Hired,factory.Molding,
                park.Vacuum,market.Clear);
        }

        public void OnChanged()
        {
            bool delivered = delivery.State.completed > orders;
            int incident = -1;
            for (int i=0;i<broken.Length;i++)
                if (broken[i] != model.Residents.districts[i].broken || ruined[i]!=model.Residents.districts[i].ruined) incident = i;
            var old = last;
            Remember();
            if (last.cash > old.cash)
            {
                if (last.count < old.count || delivery.Driving || delivered || last.sold > old.sold)
                {
                    if (coinTime<=0 && plan.coinSeconds>0)
                    {
                        coinTime = plan.coinSeconds;
                        coinOrigin = delivery.Driving || delivered || last.count >= old.count
                            ? hud.Play.position : hud.Pack.position;
                        coin.position = coinOrigin;
                        coin.gameObject.SetActive(true);
                    }
                }
                income = (cashTime>0 ? income : 0) + last.cash-old.cash;
                cashTime = plan.paymentSeconds;
                amount.text = text.Format("fx.cash",income);
            }
            if (last.count > old.count)
            {
                collected = (pickupTime>0 ? collected : 0) + last.count-old.count;
                pickupTime = plan.collectionSeconds;
                pickup.text = text.Format("fx.pick",collected);
            }
            else if (last.count < old.count)
            {
                pickupTime = 0;
                pickup.enabled = false;
                hud.Pack.localScale = Vector3.one;
            }

            if (incident >= 0)
            {
                bool damaged = broken[incident];
                audio.Play(damaged ? Sound.Damage : Sound.Repair);
                Celebrate(ruined[incident] ? "decay.ruins" : damaged ? upkeep.Damage(incident) : "fx.repaired");
                if (damaged) message.color = HudFactory.Brick;
            }
            else if (delivered)
            {
                Celebrate("fx.delivered");
                message.color = HudFactory.Ochre;
            }
            else if (last.next!=old.next)
            {
                switch (old.next)
                {
                    case Upgrade.Crusher: Celebrate("fx.crusher",city.line.transform); break;
                    case Upgrade.Assistant: Celebrate("fx.helper",city.helper); break;
                    case Upgrade.Conveyor: Celebrate("fx.belt",district.Conveyor); break;
                    case Upgrade.Park: Celebrate("fx.park",city.park.transform); break;
                    default: Celebrate("fx.pack"); break;
                }
            }
            else if (!old.molding && last.molding) Celebrate("fx.mold",factory.MoldView);
            else if (!old.hired && last.hired) Celebrate("fx.sorter",factory.WorkerView);
            else if (!old.sorting && last.sorting) Celebrate("fx.sort",factory.SorterView);
            else if (!old.market && last.market) Celebrate("trade.done");
            else if (!old.ride && last.ride) Celebrate("yard.done",yard.RideView);
            else if (last.seats>old.seats) Celebrate("fx.seat",yard.RideView);
            else if (!old.loader && last.loader) Celebrate("fx.loader",yard.TruckView);
            else if (!old.press && last.press) Celebrate("fx.press",yard.PressView);
            else if (!old.fountain && last.fountain) Celebrate("fx.fountain",park.FountainView);
            else if (!old.vacuum && last.vacuum) Celebrate("fx.vacuum");
            else if (last.quests>old.quests) Celebrate("fx.quest");
            else if (last.cleared!=old.cleared && last.cleared==model.Total) Celebrate("fx.clean");
        }

        void Celebrate(string key, Transform view = null)
        {
            noticeTime = plan.noticeSeconds;
            message.color = HudFactory.Pine;
            message.text = text[key];
            if (!view) return;
            if (building) building.localScale = scale;
            building = view;
            scale = view.localScale;
            buildTime = plan.constructionSeconds;
        }

        public void Translate()
        {
            readout.Invalidate();
            marketStatus = null;
            noticeTime = 0;
            fade.alpha = 0;
            notice.localScale = Vector3.one;
        }

        void MarketInfo(bool available)
        {
            bool local = !delivery.Driving && yard.Inside && Vector3.Distance(city.worker.position,
                model.Config.playground.origin+model.Config.playground.sale) < plan.stationRadius;
            bool visible = available && (delivery.Driving ? delivery.Position.z >= model.Config.passageEnd : local ||
                (market.Inside && Vector3.Distance(city.worker.position,city.marketSale.position)<plan.stationRadius));
            if (tradeInfo.gameObject.activeSelf != visible) tradeInfo.gameObject.SetActive(visible);
            if (!visible) return;
            var status = (delivery.Available,delivery.State.loaded,delivery.State.phase,local,market.Clear);
            if (marketStatus.HasValue && marketStatus.Value == status) return;
            marketStatus = status;
            var prices = model.Config.trade;
            if (local)
            {
                kioskLabel.text = text.Format("trade.yard",prices.cardboard,prices.bale);
                dockLabel.text = text.Format("trade.block",prices.block);
                return;
            }
            kioskLabel.text = text.Format("trade.glass",prices.glass,prices.sortedGlass);
            if (!delivery.Available)
            {
                dockLabel.text = market.Clear ? text["order.mold"] :
                    text.Format("trade.folded",model.CardboardCapacity);
                return;
            }
            dockLabel.text = delivery.State.phase == Trip.Returning ? text["trade.complete"] :
                delivery.Driving ? text.Format("trade.dock",delivery.Required-delivery.State.loaded,delivery.Required) :
                text.Format(delivery.Loading ? "trade.cargo" : "trade.order",delivery.Required);
        }

        public void Tick(float dt)
        {
            if (coinTime>0)
            {
                coinTime = Mathf.Max(0,coinTime-dt);
                float progress = 1-coinTime/plan.coinSeconds;
                coin.position = Vector3.Lerp(coinOrigin,hud.Money.position,progress)
                    + Vector3.up*(plan.coinArc*Mathf.Sin(progress*Mathf.PI)*hud.Play.lossyScale.y);
                if (coinTime<=0) coin.gameObject.SetActive(false);
            }
            if (cashTime > 0)
            {
                cashTime = Mathf.Max(0,cashTime-dt);
                float cash = cashTime/plan.paymentSeconds;
                amount.enabled = cashTime > 0;
                amount.rectTransform.anchoredPosition = amountOrigin + Vector2.up*(10*(1-cash));
                hud.Money.localScale = Vector3.one*(1+plan.pulse*.45f*cash*cash);
            }
            if (pickupTime > 0)
            {
                pickupTime = Mathf.Max(0,pickupTime-dt);
                float count = pickupTime/plan.collectionSeconds;
                pickup.enabled = pickupTime > 0;
                pickup.rectTransform.anchoredPosition = new Vector2(85,36*(1-count));
                hud.Pack.localScale = Vector3.one*(1+plan.pulse*count*count);
            }
            if (noticeTime > 0)
            {
                noticeTime = Mathf.Max(0,noticeTime-dt);
                float t = noticeTime/plan.noticeSeconds;
                fade.alpha = Mathf.Clamp01(t*5);
                notice.localScale = Vector3.one*(1+plan.pulse*t*t);
            }
            if (building)
            {
                buildTime = Mathf.Max(0,buildTime-dt);
                float u = 1-buildTime/plan.constructionSeconds;
                float rise = 1-Mathf.Cos(u*Mathf.PI*2)*(1-u)*(1-u);
                building.localScale = Vector3.Scale(scale,new Vector3(1,Mathf.Max(.05f,rise),1));
                if (buildTime<=0) { building.localScale = scale; building = null; }
            }
            bool busy = hud.ActionBusy;
            var station = delivery.Driving || busy ? default : StationStatus.Nearby(city,model,yard,factory,conveyor);
            MarketInfo(!busy && station.Kind == Recipe.None);
            ProductionReadout.PlacePanel(tradeInfo,hud.PlayerBounds,157);
            readout.Draw(station,hud.PlayerBounds);
            hud.ContextPanel = station.Kind != Recipe.None ? readout.Card :
                tradeInfo.gameObject.activeSelf ? tradeInfo : null;
        }
    }
}
