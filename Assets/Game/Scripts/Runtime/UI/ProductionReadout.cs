using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    internal sealed class ProductionReadout
    {
        readonly GameText text;
        readonly RectTransform card, fill;
        readonly Text recipe, quantity;
        StationStatus last;

        public ProductionReadout(HudFactory ui, Transform parent, GameText text)
        {
            this.text = text;
            card = ui.Icon(parent,Glyph.Plate,0,80,392,112,new Vector2(.5f,0)).rectTransform;
            recipe = ui.Label(card,"",0,26,365,38,22);
            quantity = ui.Label(card,"",0,-9,359,30,19);
            fill = ui.Icon(card,Glyph.Green,-171,-33,342,12).rectTransform;
            fill.pivot = new Vector2(0,.5f);
            card.gameObject.SetActive(false);
        }

        public void Invalidate() => last = default;

        public void Draw(StationStatus s)
        {
            bool visible = s.Kind != Recipe.None;
            if (card.gameObject.activeSelf != visible) card.gameObject.SetActive(visible);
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
