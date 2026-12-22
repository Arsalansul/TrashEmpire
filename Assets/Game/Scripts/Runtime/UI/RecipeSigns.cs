using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    internal sealed class RecipeSigns
    {
        readonly CityNavigation nav;
        readonly GameText text;
        readonly ShiftConfig config;
        readonly RectTransform[] signs;
        readonly Text[] labels;
        readonly string[] shown;
        readonly Text automatic;
        readonly RectTransform marker;
        readonly Vector2[] screen;
        readonly bool[] visible;

        public RecipeSigns(HudFactory ui,Transform play,GameText text,CityNavigation nav,ShiftConfig config)
        {
            this.nav=nav;
            this.text=text;
            this.config=config;
            signs=new RectTransform[nav.Places.Length];
            labels=new Text[signs.Length];
            visible=new bool[signs.Length];
            screen=new Vector2[signs.Length];
            marker=ui.Icon(play,Glyph.Circle,0,0,76,49).rectTransform;
            marker.GetComponent<Image>().color=new Color32(70,255,133,75);
            marker.gameObject.SetActive(false);
            shown=new string[signs.Length];
            for(int i=0;i<signs.Length;i++)
            {
                var p=nav.Places[i];
                bool press=p.Id==Stop.Press;
                var panel=signs[i]=ui.Icon(play,Glyph.Plate,0,0,186,press ? 116 : 81).rectTransform;
                labels[i]=ui.Label(panel,"",0,press ? -36 : -19,172,32,19);
                float y=press ? 34 : 15;
                if (p.Counter.HasValue)
                {
                    for(int j=0;j<p.Goods.Length;j++)
                        ui.Item(panel,p.Goods[j],-16+(j-p.Goods.Length*.5f)*34,y,33);
                    ui.Label(panel,"→",40,y,30,35,21);
                    ui.Icon(panel,Glyph.Coin,69,y,32,32);
                }
                else if (p.Goods.Length==2)
                {
                    ui.Item(panel,p.Goods[0],-58,y,36);
                    ui.Label(panel,Recipe(p.Id),0,y,75,36,19);
                    ui.Item(panel,p.Goods[1],58,y,36);
                    if (press)
                    {
                        ui.Item(panel,Cargo.Flakes,-58,0,32);
                        automatic=ui.Label(panel,"",0,0,82,32,16);
                        ui.Item(panel,Cargo.Block,58,0,32);
                    }
                }
                else if (p.Goods.Length==1) ui.Item(panel,p.Goods[0],0,y,35);
                else ui.Icon(panel,Glyph.Trees,0,y,36,34);
                panel.gameObject.SetActive(false);
            }
            Translate();
        }

        string Recipe(Stop id) => id switch
        {
            Stop.Press => config.playground.inputPerUnit+" → 1",
            Stop.Molder => config.factory.blocksPerCrate+" → 1",
            _ => "1 → 1"
        };

        public void Translate()
        {
            System.Array.Clear(shown,0,shown.Length);
            automatic.text=text["route.auto"]+" →";
        }

        public void Track(Camera camera,RectTransform play,bool driving,RectTransform bag)
        {
            int nearest=-1;
            float best=config.recipeRange*config.recipeRange;
            for(int i=0;!driving && i<signs.Length;i++)
            {
                var p=nav.Places[i];
                float distance=(nav.Player-nav.Interaction(p)).sqrMagnitude;
                if (distance>=best || nav.Locked(p)!=null) continue;
                nearest=i;
                best=distance;
            }
            var bounds=play.rect;
            for(int i=0;i<signs.Length;i++)
            {
                var p=nav.Places[i];
                visible[i]=!driving && nav.Locked(p)==null;
                if (!visible[i]) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(play,
                    camera.WorldToScreenPoint(p.At+Vector3.up*config.recipeHeight),null,out var at);
                if (i==nearest)
                {
                    float half=signs[i].rect.height/2;
                    if (bag.gameObject.activeSelf)
                    {
                        Vector2 delta=at-(Vector2)bag.localPosition;
                        float clearance=half+bag.rect.height/2+6;
                        if (Mathf.Abs(delta.x)<160 && Mathf.Abs(delta.y)<clearance)
                        {
                            float above=bag.localPosition.y+clearance;
                            if (above<bounds.yMax-158-half) at.y=above;
                            else at.x=bag.localPosition.x+(bag.localPosition.x>0 ? -162 : 162);
                        }
                    }
                    at.x=Mathf.Clamp(at.x,bounds.xMin+96,bounds.xMax-96);
                    at.y=Mathf.Clamp(at.y,bounds.yMin+half+12,bounds.yMax-158-half);
                }
                else visible[i]=at.y>bounds.yMin+156 && at.y<bounds.yMax-215 &&
                    Mathf.Abs(at.x)<bounds.width/2-85;
                screen[i]=at;
            }
            bool highlight=false;
            for(int i=0;i<signs.Length;i++)
            {
                var sign=signs[i];
                var p=nav.Places[i];
                bool focus=i==nearest;
                if (visible[i] && !focus)
                {
                    for(int j=0;j<signs.Length;j++)
                    {
                        if (!visible[j] || j!=nearest && j>=i) continue;
                        var delta=screen[i]-screen[j];
                        if (Mathf.Abs(delta.x)<164 && Mathf.Abs(delta.y)<95) { visible[i]=false; break; }
                    }
                }
                if (sign.gameObject.activeSelf!=visible[i]) sign.gameObject.SetActive(visible[i]);
                if (!visible[i]) continue;
                sign.anchoredPosition=screen[i];
                sign.localScale=Vector3.one*(focus ? 1 : .72f);
                string action=nav.Action(p);
                string key=action ?? p.Name;
                if (shown[i]!=key)
                {
                    labels[i].text=text[key];
                    labels[i].color=nav.Broken(p) ? new Color32(255,103,85,255) :
                        action!=null ? new Color32(140,255,142,255) : Color.white;
                    shown[i]=key;
                }
                if (focus && action!=null && !nav.Broken(p))
                {
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(play,
                        camera.WorldToScreenPoint(nav.Interaction(p)),null,out var point);
                    marker.anchoredPosition=point;
                    highlight=(nav.Player-nav.Interaction(p)).sqrMagnitude>p.Radius*p.Radius;
                }
            }
            if (marker.gameObject.activeSelf!=highlight) marker.gameObject.SetActive(highlight);
        }
    }
}
