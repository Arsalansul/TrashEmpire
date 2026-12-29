using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    internal sealed class CarouselSign
    {
        readonly HudProgressBar bar;
        readonly Text title, progress, status;
        readonly Image block;
        readonly GameText text;
        int lastSeats=-1, lastBoxes=-1;

        public CarouselSign(HudFactory ui,RectTransform panel,GameText text)
        {
            this.text=text;
            panel.sizeDelta=new Vector2(186,110);
            title=ui.Label(panel,"",0,34,172,31,21);
            bar=new HudProgressBar(ui,panel,0,1,158);
            progress=ui.Label(panel,"",0,1,156,28,18);
            block=ui.Item(panel,Cargo.Block,-63,-32,29);
            status=ui.Label(panel,"",0,-32,176,32,18);
            Translate();
        }

        public void Translate()
        {
            title.text=text["yard.carousel"];
            lastSeats=-1;
        }

        public void Draw(int installed,int total,int boxes)
        {
            if(lastSeats==installed && lastBoxes==boxes) return;
            lastSeats=installed;
            lastBoxes=boxes;
            int left=total-installed;
            bar.Set((float)installed/total);
            progress.text=text.Format("yard.repair",installed,total);
            block.gameObject.SetActive(left>0);
            status.rectTransform.anchoredPosition=new Vector2(left>0 ? 18 : 0,-32);
            status.rectTransform.sizeDelta=new Vector2(left>0 ? 135 : 176,32);
            status.text=left>0 ? text.Format("yard.blocksLeft",left) :
                boxes>0 ? text.Format("yard.boxesLeft",boxes) : text["yard.running"];
            status.color=left>0 || boxes>0 ? new Color32(255,218,99,255) : new Color32(140,255,142,255);
        }
    }

    internal sealed class RecipeSigns
    {
        readonly CityNavigation nav;
        readonly GameText text;
        readonly ShiftConfig config;
        readonly RectTransform[] signs;
        readonly Text[] labels;
        readonly string[] shown;
        readonly Text automatic;
        readonly CarouselSign carousel;
        readonly DeliverySession delivery;
        readonly RectTransform driveButton, orderButton, crate;
        readonly Text driveLabel, orderLabel;
        readonly int depot;
        readonly RectTransform marker;
        readonly Vector2[] screen;
        readonly bool[] visible;

        public RecipeSigns(HudFactory ui,Transform play,GameText text,CityNavigation nav,ShiftConfig config,DeliverySession delivery,UnityEngine.Events.UnityAction openOrder)
        {
            this.delivery=delivery;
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
                if(p.Id==Stop.Carousel){
                    carousel=new CarouselSign(ui,panel,text);
                    panel.gameObject.SetActive(false);
                    continue;
                }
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
                else if (p.Id==Stop.Depot)
                {
                    depot=i;
                    crate=ui.Item(panel,Cargo.Crate,0,y,35).rectTransform;
                    driveButton=ui.Button(panel,HudFactory.Center,0,-21,170,62,delivery.Board);
                    driveButton.name="Drive";
                    driveLabel=ui.Label(driveButton,"",0,0,156,50,26);
                    driveButton.gameObject.SetActive(false);
                    orderButton=ui.Button(panel,HudFactory.Center,0,-21,174,62,openOrder);
                    orderButton.name="DepotOrder";
                    orderLabel=ui.Label(orderButton,"",0,0,166,52,20);
                    orderButton.gameObject.SetActive(false);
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
            carousel.Translate();
            System.Array.Clear(shown,0,shown.Length);
            driveLabel.text=text["trip.start"];
            orderLabel.text=text["trip.accept"];
            automatic.text=text["route.auto"]+" →";
        }

        // All positions are local to the play area, independent of the screen resolution.
        internal static Vector2 AvoidPlayer(Vector2 at, Vector2 size, Rect player, Rect bounds, float top)
        {
            Vector2 half = size * .5f;
            if (!player.Overlaps(new Rect(at - half, size))) return at;
            float above = player.yMax + half.y;
            if (above + half.y <= top) at.y = above;
            else
            {
                float left = player.xMin - half.x, right = player.xMax + half.x;
                bool fitsLeft = left - half.x >= bounds.xMin;
                bool fitsRight = right + half.x <= bounds.xMax;
                if (fitsLeft || fitsRight)
                    at.x = fitsLeft && (!fitsRight || player.center.x >= bounds.center.x) ? left : right;
                else at.y = player.yMin - half.y;
            }
            return at;
        }

        public void Track(Camera camera,RectTransform play,bool driving,Rect player, float top)
        {
            bool board=!driving && delivery.CanBoard;
            bool offer=!driving && delivery.CanOrder;
            if (driveButton.gameObject.activeSelf!=board || orderButton.gameObject.activeSelf!=offer)
            {
                driveButton.gameObject.SetActive(board);
                orderButton.gameObject.SetActive(offer);
                labels[depot].enabled=!(board || offer);
                crate.anchoredPosition=new Vector2(0,board || offer ? 32 : 15);
                signs[depot].sizeDelta=new Vector2(186,board || offer ? 118 : 81);
            }
            bool focusDepot=board || (offer && delivery.AtDock);
            int nearest=focusDepot ? depot : -1;
            float best=config.recipeRange*config.recipeRange;
            for(int i=0;!focusDepot && !driving && i<signs.Length;i++)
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
                visible[i]=!driving && nav.Locked(p)==null && (!nav.Broken(p) || p.Id==Stop.Molder);
                if (!visible[i]) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(play,
                    camera.WorldToScreenPoint(p.At+Vector3.up*config.recipeHeight),null,out var at);
                if (p.Id == Stop.Fountain && nav.DancingFountain)
                    at.x += (at.x > bounds.xMax - signs[i].rect.width - 50 ? -1 : 1) * (signs[i].rect.width/2 + 50);
                if (i==nearest)
                {
                    float half=signs[i].rect.height/2;
                    at.x=Mathf.Clamp(at.x,bounds.xMin+96,bounds.xMax-96);
                    at.y=Mathf.Clamp(at.y,bounds.yMin+half+12,top-half);
                }
                else visible[i]=at.y>bounds.yMin+156 && at.y<bounds.yMax-215 &&
                    Mathf.Abs(at.x)<bounds.width/2-85;
                if (visible[i])
                    at = AvoidPlayer(at, signs[i].rect.size * (i == nearest ? 1 : .72f), player, bounds, top);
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
                string key=i==depot && delivery.Loading && delivery.Ready ? p.Name : action ?? p.Name;
                if(p.Id==Stop.Carousel)
                    carousel.Draw(nav.InstalledSeats,config.playground.seats,nav.SeatsLeft==0 ? nav.BoxesLeft : 0);
                else if (shown[i]!=key)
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
