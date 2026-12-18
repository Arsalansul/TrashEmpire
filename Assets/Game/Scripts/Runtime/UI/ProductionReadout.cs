using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    internal sealed class ProductionReadout
    {
        readonly GameText text;
        readonly RectTransform card, fill;
        readonly Text recipe, quantity, routing;
        readonly Playground yard;
        readonly ShiftModel model;
        readonly RectTransform choices;
        readonly Text[] labels = new Text[3];
        readonly Image[] buttons = new Image[3];
        readonly string[] keys = { "route.auto","route.sell","route.make" };
        (PlasticMode mode, bool enabled, bool reserve, int missing, int shipment)? shown;
        StationStatus last;

        public ProductionReadout(HudFactory ui, Transform parent, GameText text, Playground yard, ShiftModel model)
        {
            this.text = text;
            this.yard = yard;
            this.model = model;
            card = ui.Icon(parent,Glyph.Plate,0,80,392,112,new Vector2(.5f,0)).rectTransform;
            recipe = ui.Label(card,"",0,26,365,38,22);
            quantity = ui.Label(card,"",0,-9,359,30,19);
            fill = ui.Icon(card,Glyph.Green,-171,-33,342,12).rectTransform;
            fill.pivot = new Vector2(0,.5f);
            choices = ui.Icon(parent,Glyph.Plate,-212,0,392,104,new Vector2(1,.5f)).rectTransform;
            choices.gameObject.SetActive(false);
            routing = ui.Label(choices,"",0,27,372,35,19);
            for (int i=0;i<labels.Length;i++)
            {
                var mode = (PlasticMode)i;
                var button = ui.Button(choices,HudFactory.Center,(i-1)*124,-17,120,48,()=>yard.Route(mode));
                buttons[i] = button.GetComponent<Image>();
                labels[i] = ui.Label(button,"",0,0,114,42,17);
            }
            card.gameObject.SetActive(false);
        }

        public void Invalidate()
        {
            last = default;
            shown = null;
        }

        void DrawRouting(bool visible)
        {
            if (choices.gameObject.activeSelf != visible) choices.gameObject.SetActive(visible);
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
                labels[i].color = selected ? new Color32(255,234,115,255) : Color.white;
                buttons[i].GetComponent<Button>().interactable = yard.CanRoute;
            }
            routing.text = !yard.CanRoute ? text["route.locked"] :
                yard.Reserve ? state.mode == PlasticMode.Auto ? text.Format("route.need",missing) : text["route.all"] :
                state.shipment>0 ? text.Format("route.last",state.shipment) :
                text.Format("route.price",model.Line.Recipe.unitPrice);
        }

        public void Draw(StationStatus s)
        {
            bool visible = s.Kind != Recipe.None;
            if (card.gameObject.activeSelf != visible) card.gameObject.SetActive(visible);
            DrawRouting(s.Kind == Recipe.Plastic && model.Has(Upgrade.Conveyor));
            if (visible)
            {
                if (s.Kind != last.Kind)
                {
                    string key = s.Kind switch
                    {
                        Recipe.Plastic => "recipe.plastic",
                        Recipe.Blocks => "recipe.blocks",
                        Recipe.Glass => "recipe.glass",
                        Recipe.Crate => "recipe.crate",
                        _ => "recipe.paper"
                    };
                    recipe.text = text.Format(key,s.Required,s.Seconds);
                }
                if (s.Kind!=last.Kind || s.Input!=last.Input || s.Output!=last.Output || s.Blocked!=last.Blocked)
                {
                    quantity.text = s.Blocked ? text["recipe.full"] : text.Format("recipe.stock",s.Input,s.Output);
                    quantity.color = s.Blocked ? new Color32(255,208,65,255) : new Color32(167,238,255,255);
                }
                fill.sizeDelta = new Vector2(342*s.Progress,12);
            }
            last = s;
        }
    }
}
