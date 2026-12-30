using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    internal sealed class ProductionReadout
    {
        readonly GameText text;
        readonly RectTransform card;
        readonly Vector2 collapsedSize;
        public RectTransform Card => card;
        readonly HudProgressBar bar;
        readonly Text recipe, quantity, routing;
        readonly Playground yard;
        readonly ShiftModel model;
        readonly RectTransform choices;
        readonly Text[] labels = new Text[3];
        readonly Image[] buttons = new Image[3];
        readonly string[] keys = { "route.auto","route.sell","route.make" };
        (PlasticMode mode, bool enabled, bool reserve, int missing, int shipment)? shown;
        StationStatus last;
        string lastAction;

        public ProductionReadout(HudFactory ui, Transform parent, GameText text, Playground yard, ShiftModel model)
        {
            this.text = text;
            this.yard = yard;
            this.model = model;
            card = ui.Icon(parent, UiId.ProductionReadout_Card).rectTransform;
            collapsedSize=card.sizeDelta;
            var details = ui.Rect(card, UiId.ProductionReadout_Details);
            recipe = ui.Label(details, UiId.ProductionReadout_Recipe, "");
            quantity = ui.Label(details, UiId.ProductionReadout_Quantity, "");
            bar = new HudProgressBar(ui,details,0,-33);
            choices = ui.Rect(card, UiId.ProductionReadout_Choices);
            choices.gameObject.SetActive(false);
            routing = ui.Label(choices, UiId.ProductionReadout_Routing, "");
            for (int i=0;i<labels.Length;i++)
            {
                var mode = (PlasticMode)i;
                var button = ui.Button(choices, UiId.ProductionReadout_Button, ()=>yard.Route(mode), x: (i-1)*124);
                buttons[i] = button.GetComponent<Image>();
                labels[i] = ui.Label(button, UiId.ProductionReadout_Labels, "");
            }
            card.gameObject.SetActive(false);
        }

        internal static (Vector2 position, float scale) PanelPosition(Rect area, Rect player, Vector2 size, float bottom)
        {
            var normal = new Vector2(0, bottom);
            var center = new Vector2(area.center.x, area.yMin + bottom);
            if (!player.Overlaps(new Rect(center - size / 2, size))) return (normal,1f);

            // Move to the roomier edge, above the joystick or shop controls.
            float side = player.center.x >= area.center.x ? -1 : 1;
            float width = Mathf.Min(size.x,area.width/2 - player.width/2 - 20);
            float x = (area.width - width) / 2 - 12;
            return (new Vector2(side * x, (side < 0 ? 185 : 215) + size.y / 2),width / size.x);
        }

        internal static void PlacePanel(RectTransform panel, Rect player, float bottom)
        {
            if (!panel.gameObject.activeSelf) return;
            var area = ((RectTransform)panel.parent).rect;
            var size = panel.rect.size;
            var (position,scale) = PanelPosition(area,player,size,bottom);
            panel.localScale = Vector3.one * scale;
            panel.anchoredPosition = position;
        }

        public void Invalidate()
        {
            last = default;
            shown = null;
        }

        void DrawRouting(bool visible)
        {
            if (choices.gameObject.activeSelf != visible)
            {
                choices.gameObject.SetActive(visible);
                card.sizeDelta = visible ? collapsedSize + Vector2.up*(choices.rect.height-6) : collapsedSize;
            }
            if (!visible) return;
            var state = yard.State;
            int missing = state.MissingPlastic(model.Config.playground,model);
            var now = (state.mode,yard.CanRoute,yard.Reserve,missing,state.shipment);
            if (shown.HasValue && shown.Value == now) return;
            shown = now;
            for(int i=0;i<buttons.Length;i++)
            {
                bool selected = (int)state.mode == i;
                labels[i].text = text[keys[i]];
                buttons[i].color = !yard.CanRoute ? Color.gray : selected ? Color.white : new Color(.45f,.52f,.64f);
                labels[i].color = Color.white;
                buttons[i].GetComponent<Button>().interactable = yard.CanRoute;
            }
            routing.text = !yard.CanRoute ? text["route.locked"] :
                yard.Reserve ? state.mode == PlasticMode.Auto ? text.Format("route.need",missing) : text["route.all"] :
                state.shipment>0 ? text.Format("route.last",state.shipment) :
                text.Format("route.price",model.Line.Recipe.unitPrice);
        }

        public void Draw(StationStatus s, Rect player)
        {
            bool visible = s.Kind != Recipe.None;
            if (card.gameObject.activeSelf != visible) card.gameObject.SetActive(visible);
            DrawRouting(s.Kind == Recipe.Plastic && model.Has(Upgrade.Conveyor));
            if (visible)
            {
                PlacePanel(card,player,108 + card.rect.height / 2);
                var warning = s.Warning(model);
                bool changed = s.Kind != last.Kind || warning.action != lastAction;
                if (changed)
                {
                    string key = s.Kind switch
                    {
                        Recipe.Plastic => "recipe.plastic",
                        Recipe.Blocks => "recipe.blocks",
                        Recipe.Glass => "recipe.glass",
                        Recipe.Crate => "recipe.crate",
                        _ => "recipe.paper"
                    };
                    recipe.text = warning.title!=null ? text[warning.title] : text.Format(key,s.Required,s.Seconds);
                }
                if (changed || s.Input!=last.Input || s.Output!=last.Output)
                {
                    quantity.text = warning.action!=null ? text[warning.action] : text.Format("recipe.stock",s.Input,s.Output);
                    quantity.color = warning.action!=null ? HudFactory.Brick : HudFactory.Pine;
                }
                lastAction = warning.action;
                bar.Set(s.Progress);
            }
            last = s;
        }
    }
}
