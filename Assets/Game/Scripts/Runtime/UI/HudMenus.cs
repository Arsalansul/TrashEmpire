using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    internal sealed class HudMenus
    {
        readonly CityNavigation navigation;
        readonly HudFactory ui;
        readonly GameText text;
        readonly ProjectOpening opening;
        readonly ProjectView projects;
        readonly CityUpkeep upkeep;
        readonly DeliverySession delivery;
        readonly FactorySession factory;
        readonly Playground yard;
        readonly RectTransform root, play, joystick;
        readonly Camera camera;
        readonly ShiftModel model;
        RectTransform overlay;
        Vector3 position;
        Quaternion rotation;
        float zoom;
        public bool IsOpen => overlay && overlay.gameObject.activeSelf;

        public HudMenus(CityNavigation navigation, HudFactory ui, RectTransform root, RectTransform play, Camera camera, ShiftModel model, RectTransform joystick, GameText text, Playground yard, FactorySession factory, DeliverySession delivery, CityUpkeep upkeep, ProjectView projects, ProjectOpening opening)
        {
            this.navigation = navigation;
            this.opening = opening;
            this.projects = projects;
            this.upkeep = upkeep;
            this.delivery = delivery;
            this.factory = factory;
            this.yard = yard;
            this.text = text;
            this.ui = ui;
            this.root = root;
            this.play = play;
            this.camera = camera;
            this.model = model;
            this.joystick = joystick;
        }

        public void Close()
        {
            if (!IsOpen) return;
            if (projects.Preview>=0) projects.Show(-1);
            if (camera) camera.transform.SetPositionAndRotation(position, rotation);
            if (camera) camera.orthographicSize = zoom;
            overlay.gameObject.SetActive(false);
            Object.Destroy(overlay.gameObject);
            play.gameObject.SetActive(true);
            if (volumeEdited)
            {
                volumeEdited = false;
                model.CommitVolume();
            }
        }

        void Open()
        {
            position = camera.transform.position;
            rotation = camera.transform.rotation;
            zoom = camera.orthographicSize;
            play.gameObject.SetActive(false);
            overlay = ui.Rect(root, "Overlay", HudFactory.Center, 0, 0, 0, 0);
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
        }

        internal RectTransform Districts(string title)
        {
            Open();
            overlay.gameObject.AddComponent<Image>().color = new Color(.02f, .05f, .17f, .65f);
            var card = ui.Icon(overlay, Glyph.Plate, 0, 0, 842, 486).rectTransform;
            ui.Icon(card, Glyph.Trees, -363, 187, 65, 65);
            ui.Label(card, title, 0, 187, 625, 54, 34);
            CloseButton(card);
            return card;
        }

        RectTransform Window(string title, Glyph icon)
        {
            Open();
            var shade = overlay.gameObject.AddComponent<Image>();
            shade.color = new Color(.02f, .05f, .17f, .58f);
            var card = ui.Icon(overlay, Glyph.Plate, 0, 0, 580, 370).rectTransform;
            ui.Icon(card, icon, -199, 116, 87, 87);
            ui.Label(card, title, 0, 116, 310, 66, 39);
            CloseButton(card);
            return card;
        }

        void CloseButton(RectTransform panel)
        {
            var close = ui.Button(panel, Vector2.one, -53, -50, 69, 65, Close);
            ui.Icon(close, Glyph.Close, 0, 0, 38, 38);
        }

        public void PickupFilters()
        {
            var card = Window(text["pickup.title"],Glyph.Pack);
            var options = new[] { PickupBlock.Paused, PickupBlock.Plastic, PickupBlock.Cardboard, PickupBlock.Glass, PickupBlock.Products };
            var keys = new[] { "pickup.auto", "pickup.plastic", "pickup.box", "pickup.glass", "pickup.products" };
            var states = new Text[options.Length];
            void Draw()
            {
                for (int i = 0; i < options.Length; i++)
                {
                    bool on = i == 0 ? model.AutoPickup : (model.Blocked & options[i]) == 0;
                    states[i].text = text[on ? "pickup.on" : "pickup.off"];
                    states[i].color = on ? new Color32(122,244,187,255) : new Color32(255,183,140,255);
                }
            }
            for (int i = 0; i < options.Length; i++)
            {
                var option = options[i];
                var row = ui.Button(card,HudFactory.Center,0,48-i*49,500,48,() =>
                {
                    model.TogglePickup(option);
                    Draw();
                },i == 0 ? Glyph.Blue : Glyph.Plate, Sound.Toggle);
                ui.Label(row,text[keys[i]],-72,0,312,46,23);
                states[i] = ui.Label(row,"",155,0,145,46,23);
            }
            Draw();
        }

        public void Map()
        {
            Open();
            var map = new NavigationMap(ui,text,navigation,upkeep,camera,overlay,Close);
            map.Draw(delivery.State.completed>0 ? () => { Close(); Projects(); } : null);
        }

        public void Projects()
        {
            var card = Districts(text["city.projects"]);
            var p = model.Config.projects;
            var state = yard.State.projects;
            int trips = delivery.State.completed;
            ui.Label(card,text.Format("city.balance",model.Cash),0,139,620,37,22);
            for (int i=0;i<3;i++)
            {
                int id = i;
                var row = ui.Button(card,HudFactory.Center,0,84-i*62,752,59,()=>{ Close(); Preview(id); });
                ui.Label(row,text["city.site"+i],-168,0,380,48,22);
                ui.Label(row,state.Built(p,i) ? text["city.done"] :
                    text.Format("city.paid",state.Paid(i),p.Cost(i)),186,0,305,48,22);
            }
            int left = state.Remaining(trips);
            string info = model.Residents.districts[3].AmenityDown ? text.Format("civic.paused",left) :
                !state.Complete(p) ? text["city.unlock"] : left>0 ? text.Format("city.left",left) :
                text.Format("city.festival",p.festivalCost,p.festivalTrips);
            ui.Label(card,info,0,-108,760,54,21).color = new Color32(255,220,119,255);
            if (!state.Complete(p) || left>0) return;
            for (int i=0;i<2;i++)
            {
                bool blue = i==1;
                var button = ui.Button(card,HudFactory.Center,blue ? 181 : -181,-171,340,60,() =>
                {
                    if (state.Celebrate(model,trips,blue)) { Close(); play.gameObject.SetActive(false); opening.Begin(3); }
                });
                button.GetComponent<Button>().interactable = model.Cash>=p.festivalCost;
                ui.Label(button,text[blue ? "city.blue" : "city.gold"],0,0,320,50,21);
            }
        }

        void Preview(int id)
        {
            Open();
            projects.Show(id);
            var p = model.Config.projects;
            var state = yard.State.projects;
            camera.transform.rotation = Quaternion.Euler(42,0,0);
            camera.orthographicSize = p.previewSize;
            camera.transform.position = projects.Location(id)-camera.transform.right*p.previewSize*.61f
                +Vector3.up-camera.transform.forward*38;
            var card = ui.Icon(overlay,Glyph.Plate,218,0,405,404,new Vector2(0,.5f)).rectTransform;
            ui.Label(card,text["city.site"+id],0,151,370,50,26);
            ui.Label(card,text["city.info"+id],0,88,360,74,19);
            var paid = ui.Label(card,"",0,24,370,49,20);
            var back = ui.Button(card,HudFactory.Center,0,-141,354,60,()=>{ Close(); Projects(); });
            ui.Label(back,text["city.projects"],0,0,330,50,22);
            for (int i=0;i<2;i++)
            {
                bool full = i==1;
                var pay = ui.Button(card,HudFactory.Center,full ? 92 : -92,-56,179,72,() =>
                {
                    if (!state.Fund(model,delivery.State.completed,id,full)) return;
                    Close();
                    if (state.Built(p,id)) { play.gameObject.SetActive(false); opening.Begin(id); }
                    else Preview(id);
                });
                int due = p.Cost(id)-state.Paid(id);
                int amount = Mathf.Min(model.Cash,full ? due : Mathf.Min(due,p.installment));
                pay.gameObject.SetActive(due>0 && (!full || amount>p.installment));
                pay.GetComponent<Button>().interactable = amount>0;
                ui.Label(pay,text.Format("invest",amount),0,0,168,60,20);
            }
            paid.text = state.Built(p,id) ? text["city.done"] :
                text.Format("city.paid",state.Paid(id),p.Cost(id))+" · "+text.Format("cash",model.Cash);
        }

        bool volumeEdited;

        void VolumeRow(RectTransform card, string key, float y, float gain, System.Action<float> apply)
        {
            ui.Label(card,text[key],-172,y,138,44,24);
            var percent = ui.Label(card,"",201,y,82,44,23);
            var row = ui.Rect(card,key,HudFactory.Center,40,y,272,58);
            row.gameObject.AddComponent<Image>().color = Color.clear;
            ui.Rect(row,"Track",HudFactory.Center,0,0,248,10).gameObject.AddComponent<Image>().color =
                new Color32(10,20,51,255);
            var rail = ui.Rect(row,"Rail",HudFactory.Center,0,0,248,10);
            var fill = ui.Rect(rail,"Fill",HudFactory.Center,0,0,0,0);
            fill.gameObject.AddComponent<Image>().color = new Color32(123,236,91,255);
            var handle = ui.Icon(rail,Glyph.Circle,0,0,34,24);
            var slider = row.gameObject.AddComponent<Slider>();
            slider.targetGraphic = handle;
            slider.fillRect = fill;
            slider.handleRect = handle.rectTransform;
            slider.maxValue = 100;
            slider.wholeNumbers = true;
            slider.value = gain * 100;
            percent.text = slider.value + "%";
            slider.onValueChanged.AddListener(value =>
            {
                percent.text = value + "%";
                apply(value / 100);
                volumeEdited = true;
            });
        }

        public void Settings()
        {
            var card = Window(text["settings"], Glyph.Gear);
            card.sizeDelta = new Vector2(580,560);
            foreach (RectTransform child in card)
                if (child.anchorMax == HudFactory.Center) child.anchoredPosition += Vector2.up*94;
            VolumeRow(card,"audio.music",133,model.MusicGain,v => model.SetVolume(v,model.EffectsGain));
            VolumeRow(card,"audio.effects",73,model.EffectsGain,v => model.SetVolume(model.MusicGain,v));
            Text label = null;
            var stick = ui.Button(card, HudFactory.Center, 0, 4, 414, 63, ToggleStick, sound: Sound.Toggle);
            label = ui.Label(stick, "", 0, 0, 400, 56, 29);
            void UpdateLabel() => label.text = joystick.gameObject.activeSelf ? text["hide"] : text["show"];
            void ToggleStick()
            {
                joystick.gameObject.SetActive(!joystick.gameObject.activeSelf);
                UpdateLabel();
            }
            UpdateLabel();
            var language = ui.Button(card, HudFactory.Center, 0, -66, 414, 63, () =>
            {
                Close();
                text.Toggle();
                Settings();
            }, sound: Sound.Toggle);
            ui.Label(language, text["language"], 0, 0, 400, 49, 28);
            var tutorial = ui.Button(card, HudFactory.Center, 0, -136, 414, 63, () =>
            {
                model.Tutorial.Toggle();
                Close();
                Settings();
            }, sound: Sound.Toggle);
            ui.Label(tutorial, text[model.Tutorial.Enabled ? "coach.disable" : "coach.enable"], 0, 0, 400, 49, 26);
            var resume = ui.Button(card, HudFactory.Center, 0, -206, 414, 63, Close);
            ui.Label(resume, text["resume"], 0, 0, 390, 49, 30);
        }

        public void ParkObjective(ParkSession park, string progress)
        {
            var card = Window(text["park.name"], Glyph.Trees);
            ui.Label(card,progress,0,51,500,48,27);
            ui.Label(card,text[park.ObjectiveHint],0,-17,502,84,23);
            var resume = ui.Button(card,HudFactory.Center,0,-111,414,63,Close);
            ui.Label(resume,text["resume"],0,0,390,49,30);
        }

        public void Shop()
        {
            if (!delivery.Available) { Catalog(false); return; }
            Order();
        }

        public void Order()
        {
            var card = Window(text["freight.title"],Glyph.Map);
            card.sizeDelta = new Vector2(580,460);
            foreach (RectTransform child in card)
                if (child.anchorMax == HudFactory.Center) child.anchoredPosition += Vector2.up*49;
            ui.Item(card,Cargo.Block,-205,55,45);
            ui.Item(card,Cargo.Crate,205,55,45);
            ui.Label(card,text.Format("freight.recipe",model.Config.factory.blocksPerCrate),0,55,350,54,20);
            if (delivery.Loading)
            {
                ui.Label(card,text.Format("freight.stock",delivery.State.loaded,delivery.Required,factory.State.crates),0,105,510,45,22);
                bool dock = delivery.Ready || factory.State.crates>0 || model.Carries(Cargo.Crate);
                string help = delivery.Ready ? text["trip.board"] : dock ? text["freight.dock"] :
                    text.Format("freight.make",factory.State.blocks,model.Config.factory.blocksPerCrate);
                ui.Label(card,help,0,-14,510,74,20);
                var guide = ui.Button(card,HudFactory.Center,0,-152,460,66,() =>
                {
                    upkeep.Select(-1);
                    Close();
                });
                ui.Label(guide,text["freight.guide"],0,0,440,52,23);
                int payout = delivery.Value + (delivery.State.backhaul ? delivery.Bonus : 0);
                ui.Label(card,text.Format("order.total",payout),0,-80,508,44,22).color = new Color32(255,218,99,255);
                return;
            }
            ui.Label(card,text.Format("trip.offer",delivery.Required,delivery.Value),0,106,530,50,29);
            void Accept(bool backhaul) { upkeep.Select(-1); Close(); delivery.Accept(backhaul); }
            var full = ui.Button(card,HudFactory.Center,0,-32,490,63,()=>Accept(true));
            ui.Label(full,text.Format("order.full",delivery.Value+delivery.Bonus),0,0,470,58,25);
            if (delivery.State.completed == 0)
                ui.Label(card,text.Format("order.first",delivery.Bonus,model.Config.delivery.cardboard,model.Config.delivery.glass),0,-127,535,100,23);
            else
            {
                var direct = ui.Button(card,HudFactory.Center,0,-122,490,63,()=>Accept(false));
                ui.Label(direct,text.Format("order.direct",delivery.Value),0,0,470,58,25);
            }
        }
        public void Team() => Catalog(true);

        void Catalog(bool team)
        {
            var card = Window(team ? text["team"] : text["shop"], team ? Glyph.Team : Glyph.Shop);
            if (yard.Active)
            {
                var due = factory.Open ? factory.Due(team) : yard.Due(team);
                bool enabled = factory.Open ? !factory.Locked(team) && due>0 && model.Cash>0 : yard.CanBuy(team);
                ui.Label(card, text[factory.Open ? factory.Item(team) : team ? "yard.loader" : "yard.press"],0,44,530,58,31);
                var infoKey = due == 0 ? "owned" : factory.Open ? (factory.Locked(team) ? (team ? "works.sort" : "works.hire") : "needed") : !yard.EntryClear ? "yard.entry" : team && !yard.Built ? "yard.press" : "needed";
                ui.Label(card, text.Format(infoKey,due),0,-10,540,44,24);
                var pay = ui.Button(card,HudFactory.Center,0,-99,407,83,() => { if(enabled) { if(factory.Open) factory.Buy(team); else yard.Buy(team); } Close(); });
                ui.Label(pay,enabled ? text.Format("invest",Mathf.Min(model.Cash,due)) : text["resume"],0,0,390,57,30);
                return;
            }
            var item = team ? Upgrade.Assistant : !model.Has(Upgrade.Backpack) ? Upgrade.Backpack : !model.Has(Upgrade.Crusher) ? Upgrade.Crusher : Upgrade.Conveyor;
            string name = item switch
            {
                Upgrade.Assistant => text["assistant"],
                Upgrade.Conveyor => text["conveyor"],
                Upgrade.Backpack => text.Format("backpack", model.Config.backpackCapacity),
                _ => text["crusher"]
            };
            bool owned = model.Has(item);
            string info = owned ? team ? text["assistant.info"] : text["owned"] :
                model.Next != item ? text[team ? "prerequisite" : "need.assistant"] :
                !model.Unlocked ? text["task.clean"] :
                model.Paid > 0 ? text.Format("paid", model.Paid, model.Price(item)) :
                item == Upgrade.Conveyor ? text["conveyor.info"] :
                item == Upgrade.Crusher ? text.Format("rate", model.Line.Recipe.secondsPerItem, model.Line.Recipe.unitPrice) :
                item == Upgrade.Backpack && model.Ready ? text["pickup.mix"] :
                model.Ready ? text["available"] :
                text.Format("needed", model.Price(item) - model.Cash);
            ui.Label(card, owned ? name : text.Format("price", name, model.Price(item)), 0, 44, 530, 58, 31);
            ui.Label(card, info, 0, -10, 540, 44, 24);
            bool available = !owned && model.Next == item && model.Unlocked &&
                (model.Ready || model.CanBuild && model.Cash > 0);
            var action = ui.Button(card, HudFactory.Center, 0, -99, 407, 83, () =>
            {
                if (available) model.Buy(item);
                Close();
            });
            var caption = !available ? text["resume"] : team ? text["hire"] : model.CanBuild ? text.Format("invest", Mathf.Min(model.Remaining, model.Cash)) : text["buy"];
            ui.Label(action, caption, 0, 0, 390, 57, 30);
        }
    }
}
