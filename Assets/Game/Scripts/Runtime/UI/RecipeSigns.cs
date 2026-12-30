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
            title=ui.Label(panel, UiId.RecipeSigns_CarouselSign_Title, "");
            bar=new HudProgressBar(ui,panel,0,1,158);
            progress=ui.Label(panel, UiId.RecipeSigns_CarouselSign_Progress, "");
            block=ui.Item(panel, UiId.RecipeSigns_CarouselSign_Block, Cargo.Block);
            status=ui.Label(panel, UiId.RecipeSigns_CarouselSign_Status, "");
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
            status.color=left>0 || boxes>0 ? HudFactory.Ochre : HudFactory.Pine;
        }
    }

    internal sealed class RecipeSigns
    {
        readonly CityNavigation nav;
        readonly GameText text;
        readonly ShiftConfig config;
        readonly RectTransform[] signs, icons;
        readonly Text[] labels;
        readonly string[] shown;
        readonly Text automatic;
        readonly CarouselSign carousel;
        readonly DeliverySession delivery;
        readonly RectTransform driveButton, orderButton, crate;
        readonly Text driveLabel, orderLabel;
        readonly int depot;
        readonly RectTransform marker;

        public RecipeSigns(HudFactory ui,Transform play,GameText text,CityNavigation nav,ShiftConfig config,DeliverySession delivery,UnityEngine.Events.UnityAction openOrder)
        {
            this.delivery=delivery;
            this.nav=nav;
            this.text=text;
            this.config=config;
            signs=new RectTransform[nav.Places.Length];
            icons=new RectTransform[signs.Length];
            labels=new Text[signs.Length];
            marker=ui.Icon(play, UiId.RecipeSigns_Marker).rectTransform;
            marker.GetComponent<Image>().color=new Color32(70,255,133,75);
            marker.gameObject.SetActive(false);
            shown=new string[signs.Length];
            for(int i=0;i<signs.Length;i++)
            {
                var p=nav.Places[i];
                var icon=icons[i]=ui.Icon(play, UiId.RecipeSigns_Icons).rectTransform;
                icon.GetComponent<Image>().color=HudFactory.Glass;
                var glyph=p.Id switch {
                    Stop.Crusher=>Glyph.Crusher, Stop.Press=>Glyph.Press, Stop.Sorter=>Glyph.Sorter,
                    Stop.Molder=>Glyph.Mold, Stop.Depot or Stop.Dock=>Glyph.Truck,
                    Stop.Carousel=>Glyph.Carousel, Stop.Festival=>Glyph.Party,
                    Stop.Fountain=>Glyph.Fountain, _=>Glyph.Coin
                };
                ui.Icon(icon, UiId.RecipeSigns_Icon, glyph: glyph);
                icon.gameObject.SetActive(false);
                bool press=p.Id==Stop.Press;
                var panel=signs[i]=ui.Icon(play, UiId.RecipeSigns_Signs, height: press ? 116 : 81).rectTransform;
                if(p.Id==Stop.Carousel){
                    carousel=new CarouselSign(ui,panel,text);
                    panel.gameObject.SetActive(false);
                    continue;
                }
                labels[i]=ui.Label(panel, UiId.RecipeSigns_Labels, "", y: press ? -36 : -19);
                float y=press ? 34 : 15;
                if (p.Counter.HasValue)
                {
                    for(int j=0;j<p.Goods.Length;j++)
                        ui.Item(panel, UiId.RecipeSigns_Item, p.Goods[j], x: -16+(j-p.Goods.Length*.5f)*34, y: y);
                    ui.Label(panel, UiId.RecipeSigns_Label, "→", y: y);
                    ui.Icon(panel, UiId.RecipeSigns_Coin, y: y);
                }
                else if (p.Goods.Length==2)
                {
                    ui.Item(panel, UiId.RecipeSigns_Item2, p.Goods[0], y: y);
                    ui.Label(panel, UiId.RecipeSigns_Label2, Recipe(p.Id), y: y);
                    ui.Item(panel, UiId.RecipeSigns_Item3, p.Goods[1], y: y);
                    if (press)
                    {
                        ui.Item(panel, UiId.RecipeSigns_Item4, Cargo.Flakes);
                        automatic=ui.Label(panel, UiId.RecipeSigns_Automatic, "");
                        ui.Item(panel, UiId.RecipeSigns_Item5, Cargo.Block);
                    }
                }
                else if (p.Id==Stop.Depot)
                {
                    depot=i;
                    crate=ui.Item(panel, UiId.RecipeSigns_Crate, Cargo.Crate, y: y).rectTransform;
                    driveButton=ui.Button(panel, UiId.RecipeSigns_DriveButton, delivery.Board);
                    driveButton.name="Drive";
                    driveLabel=ui.Label(driveButton, UiId.RecipeSigns_DriveLabel, "");
                    driveButton.gameObject.SetActive(false);
                    orderButton=ui.Button(panel, UiId.RecipeSigns_OrderButton, openOrder);
                    orderButton.name="DepotOrder";
                    orderLabel=ui.Label(orderButton, UiId.RecipeSigns_OrderLabel, "");
                    orderButton.gameObject.SetActive(false);
                }
                else if (p.Goods.Length==1) ui.Item(panel, UiId.RecipeSigns_Item6, p.Goods[0], y: y);
                else ui.Icon(panel, UiId.RecipeSigns_Trees, y: y);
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

        public RectTransform Detail { get; private set; }

        public bool Track(Camera camera,RectTransform play,bool driving,Rect player,float top,
            RectTransform context,bool busy,RectTransform bag)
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
            bool focusDepot=!busy && (board || (offer && delivery.AtDock));
            int nearest=focusDepot ? depot : -1;
            float best=config.recipeRange*config.recipeRange;
            for(int i=0;!focusDepot && !driving && !busy && !context && i<signs.Length;i++)
            {
                var p=nav.Places[i];
                float distance=(nav.Player-nav.Interaction(p)).sqrMagnitude;
                if (distance>=best || nav.Locked(p)!=null || nav.Broken(p)) continue;
                if(nav.Action(p)==null && p.Id!=Stop.Carousel && nav.Selected!=p) continue;
                nearest=i;
                best=distance;
            }
            var bounds=play.rect;
            bool highlight=false;
            for(int i=0;i<signs.Length;i++)
            {
                var sign=signs[i];
                var p=nav.Places[i];
                bool visible=i==nearest && !driving;
                if(sign.gameObject.activeSelf!=visible) sign.gameObject.SetActive(visible);
                if(!visible) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(play,
                    camera.WorldToScreenPoint(p.At+Vector3.up*config.recipeHeight),null,out var at);
                if(p.Id==Stop.Fountain && nav.DancingFountain)
                    at.x+=(at.x>bounds.xMax-sign.rect.width-50?-1:1)*(sign.rect.width/2+50);
                float half=sign.rect.height/2;
                at.x=Mathf.Clamp(at.x,bounds.xMin+96,bounds.xMax-96);
                at.y=Mathf.Clamp(at.y,bounds.yMin+half+100,top-half);
                sign.anchoredPosition=AvoidPlayer(at,sign.rect.size,player,bounds,top);
                string action=nav.Action(p);
                string key=i==depot && delivery.Loading && delivery.Ready ? p.Name : action ?? p.Name;
                if(p.Id==Stop.Carousel)
                    carousel.Draw(nav.InstalledSeats,config.playground.seats,nav.SeatsLeft==0 ? nav.BoxesLeft : 0);
                else if (shown[i]!=key)
                {
                    labels[i].text=text[key];
                    labels[i].color=nav.Broken(p) ? HudFactory.Brick :
                        action!=null ? HudFactory.Pine : HudFactory.Ink;
                    shown[i]=key;
                }
                if (action!=null && !nav.Broken(p))
                {
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(play,
                        camera.WorldToScreenPoint(nav.Interaction(p)),null,out var point);
                    marker.anchoredPosition=point;
                    highlight=(nav.Player-nav.Interaction(p)).sqrMagnitude>p.Radius*p.Radius;
                }
            }
            if (marker.gameObject.activeSelf!=highlight) marker.gameObject.SetActive(highlight);
            Detail=nearest>=0 ? signs[nearest] : context;
            Rect reserved=PanelBounds(Detail,play);
            // Let the player see the next stop before entering its interaction range.
            var inventory=PanelBounds(bag,play);
            float iconRange=config.recipeRange*1.75f;
            for(int i=0;i<icons.Length;i++){
                var p=nav.Places[i];
                var icon=icons[i];
                bool nearby=!driving && i!=nearest && nav.Locked(p)==null && !nav.Broken(p) &&
                    (nav.Player-p.At).sqrMagnitude<=iconRange*iconRange;
                if(nearby){
                    var screen=camera.WorldToScreenPoint(p.At+Vector3.up*config.recipeHeight);
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(play,screen,null,out var at);
                    var box=new Rect(at-Vector2.one*26,Vector2.one*52);
                    nearby=screen.z>0 && box.yMax<=top && box.yMin>=bounds.yMin+110 &&
                        box.xMin>=bounds.xMin+84 && box.xMax<=bounds.xMax-12 &&
                        !box.Overlaps(player) && !box.Overlaps(reserved) && !box.Overlaps(inventory);
                    for(int j=0;nearby && j<i;j++)
                        if(icons[j].gameObject.activeSelf && (icons[j].anchoredPosition-at).sqrMagnitude<52*52) nearby=false;
                    if(nearby) icon.anchoredPosition=at;
                }
                if(icon.gameObject.activeSelf!=nearby) icon.gameObject.SetActive(nearby);
            }
            return nearest>=0;
        }

        internal static Rect PanelBounds(RectTransform panel,RectTransform play)
        {
            if(!panel || !panel.gameObject.activeInHierarchy) return new Rect(-10000,-10000,0,0);
            Vector2 size=panel.rect.size*panel.localScale.x;
            Vector2 at=play.InverseTransformPoint(panel.position);
            return new Rect(at-size*.5f,size);
        }
    }
}
