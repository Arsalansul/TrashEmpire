using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace TrashEmpire
{
    internal sealed class NavigationMap
    {
        readonly HudFactory ui;
        readonly GameText text;
        readonly CityNavigation nav;
        readonly CityUpkeep city;
        readonly Camera camera;
        readonly RectTransform overlay;
        readonly UnityAction close;
        readonly UnityAction<int> repair;
        readonly Color warning=HudFactory.Brick;
        readonly Color good=HudFactory.Pine;
        Text notice;

        public NavigationMap(HudFactory ui,GameText text,CityNavigation nav,CityUpkeep city,
            Camera camera,RectTransform overlay,UnityAction close,UnityAction<int> repair)
        {
            this.ui=ui;
            this.text=text;
            this.nav=nav;
            this.city=city;
            this.camera=camera;
            this.overlay=overlay;
            this.close=close;
            this.repair=repair;
        }

        void Choose(CityNavigation.Place p)
        {
            string reason=nav.Driving ? "nav.driving" : p==null ? null : nav.Locked(p);
            if (reason!=null) { notice.text=text[reason]; notice.color=HudFactory.Ochre; return; }
            if (p!=null && nav.Broken(p))
            {
                close();
                repair(p.Area);
                return;
            }
            nav.Choose(p);
            close();
        }

        Vector2 mapCenter;
        float units;
        static readonly Vector3 Focus=new(12,0,15);

        Vector2 Project(Vector3 pos)
        {
            var delta=pos-Focus;
            return mapCenter+new Vector2(Vector3.Dot(delta,camera.transform.right),Vector3.Dot(delta,camera.transform.up))/units;
        }

        public void Draw(UnityAction projects, UnityAction<bool> showRequirements, UnityAction requests)
        {
            var size=overlay.rect.size;
            bool portrait=size.y>size.x;
            float scale=Mathf.Min(1, size.y/690f);
            float width=portrait ? size.x : size.x-348*scale;
            float height=portrait ? size.y-450 : size.y;
            var center=new Vector2((width-size.x)/2,(size.y-height)/2);
            mapCenter=center;
            units=Mathf.Max(152/width,100/height);
            var canvas=overlay.GetComponentInParent<Canvas>();
            camera.transform.rotation=Quaternion.Euler(65,0,0);
            camera.orthographicSize=units*Screen.height/(2*canvas.scaleFactor);
            var offset=center+(Screen.safeArea.center-new Vector2(Screen.width,Screen.height)*.5f)/canvas.scaleFactor;
            camera.transform.position=Focus-camera.transform.forward*85
                -units*(camera.transform.right*offset.x+camera.transform.up*offset.y);

            var list=ui.Icon(overlay, UiId.NavigationMap_Draw_List, x: portrait ? 0 : width/2, y: portrait ? -height/2 : 0, width: portrait ? size.x : 348, height: portrait ? 450 : 690).rectTransform;
            list.localScale=Vector3.one*scale;
            float top=list.rect.height/2;
            ui.Icon(list, UiId.NavigationMap_Draw_Navy, y: top-33, width: list.rect.width);
            ui.Label(list, UiId.NavigationMap_Draw_Navtitle, text["nav.title"], y: top-33).color=Color.white;
            var exit=ui.Button(list, UiId.NavigationMap_Draw_Exit, close);
            ui.Icon(exit, UiId.NavigationMap_Draw_Close);
            notice=ui.Label(list, UiId.NavigationMap_Draw_Notice, nav.Driving ? text["nav.driving"] :
                nav.Selected==null ? text["nav.choose"] : text[nav.Selected.Name], y: -top+94, width: list.rect.width-30);
            var reset=ui.Button(list, UiId.NavigationMap_Draw_Reset, ()=>Choose(null));
            ui.Label(reset, UiId.NavigationMap_Draw_Navauto, text["nav.auto"]);

            float rowWidth=portrait ? size.x/2-18 : 322;
            var pins=new Vector2[nav.Places.Length];
            var player=Project(nav.Player);
            var occupied=new List<Rect>();
            void Reserve(Vector2 point,float w,float h)=>occupied.Add(new Rect(point-new Vector2(w,h)*.5f,new Vector2(w,h)));
            Reserve(player,34,34);
            ui.Icon(overlay, UiId.NavigationMap_Draw_Circle, x: player.x, y: player.y);
            ui.Icon(overlay, UiId.NavigationMap_Draw_Circle2, x: player.x, y: player.y).color=good;
            for(int i=0;i<nav.Places.Length;i++)
            {
                var p=nav.Places[i];
                if (p.Id==Stop.Festival && !city.Festival) continue;
                bool locked=nav.Locked(p)!=null;
                bool broken=nav.Broken(p);
                var tint=broken ? warning : locked ? Color.gray : nav.Selected==p ? good : HudFactory.Ink;
                float x=portrait ? (i%2==0 ? -1 : 1)*size.x/4 : 0;
                float step=portrait || !city.Festival ? 45 : 41;
                float y=top-88-(portrait ? i/2 : i)*step;
                var row=ui.Button(list, UiId.NavigationMap_Draw_Row, ()=>Choose(p), glyph: nav.Selected==p ? Glyph.Work : Glyph.Plate, x: x, y: y, width: rowWidth, height: step-1);
                string mark=(i+1).ToString();
                ui.Label(row, UiId.NavigationMap_Draw_Label, mark, x: -rowWidth/2+24).color=tint;
                ui.Label(row, UiId.NavigationMap_Draw_Label2, (broken ? "! " : "")+text[p.Name], width: rowWidth-161).color=tint;
                if (locked)
                    ui.Label(row, UiId.NavigationMap_Draw_Navlocked, text["nav.locked"], x: rowWidth/2-60).color=Color.gray;
                else if (broken)
                    ui.Label(row, UiId.NavigationMap_Draw_Navrepair, text["nav.repair"], x: rowWidth/2-60).color=warning;
                else Goods(row,p,rowWidth/2-58);

                var at=Project(p.At);
                float pin=Mathf.Clamp(8/units,32,46);
                var origin=at;
                // Separate adjacent entrances while keeping the exact location visible.
                for (int j=0;j<12;j++)
                {
                    bool overlap=(at-player).magnitude<pin*.84f;
                    for (int k=0;k<i;k++) overlap|=(pins[k]-at).magnitude<pin;
                    if (!overlap) break;
                    float a=j*Mathf.PI/3;
                    at=origin+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*pin*(1+j/6);
                }
                pins[i]=at;
                Reserve(at,pin+4,pin+4);
                if (at!=origin)
                {
                    var line=ui.Rect(overlay, UiId.NavigationMap_Draw_Line, x: (at.x+origin.x)/2, y: (at.y+origin.y)/2, width: (at-origin).magnitude);
                    line.localRotation=Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.right,at-origin));
                    line.GetComponent<Image>().raycastTarget=false;
                }
                var button=ui.Button(overlay, UiId.NavigationMap_Draw_Button, ()=>Choose(p), glyph: locked || broken ? Glyph.Plate : Glyph.Navy, x: at.x, y: at.y, width: pin, height: pin);
                ui.Label(button, UiId.NavigationMap_Draw_Label3, mark, width: pin-3, height: pin-3).color=locked || broken ? tint : Color.white;
            }

            void East(bool airport)
            {
                var point=Project(nav.EastCenter(airport));
                bool locked=!nav.EastOpen(airport);
                Reserve(point,150*scale,(locked?72:46)*scale);
                var button=ui.Button(overlay, UiId.NavigationMap_Draw_Button2, ()=>
                {
                    if(nav.Driving)
                    {
                        notice.text=text["nav.driving"];
                        return;
                    }
                    if(locked)
                    {
                        close();
                        showRequirements(airport);
                        return;
                    }
                    nav.GuideEast(airport);
                    close();
                }, glyph: locked ? Glyph.Plate : Glyph.Blue, x: point.x, y: point.y, width: 150*scale, height: (locked?72:46)*scale);
                ui.Label(button, UiId.NavigationMap_Draw_Scrapairport, text[airport?"scrap.airport":"scrap.yard"], y: locked?13*scale:0, width: 140*scale, height: 34*scale);
                if(locked) ui.Label(button, UiId.NavigationMap_Draw_Easthow, text["east.how"], y: -14*scale, width: 140*scale, height: 28*scale).color=HudFactory.Ochre;
            }
            East(true);
            East(false);
            var mapBounds=new Rect(center-new Vector2(width,height)*.5f,new Vector2(width,height));
            DistrictNames(mapBounds,occupied);
            float requestWidth=Mathf.Clamp(width-242,130,240);
            var board=ui.Button(overlay, UiId.NavigationMap_Draw_Board, requests, x: requestWidth/2+6, width: requestWidth);
            var title=ui.Label(board, UiId.NavigationMap_Draw_Title, text["jobs.title"], width: requestWidth-10);
            if(city.Requests.HasReward) title.color=HudFactory.Ochre;
            if (projects!=null)
            {
                var cityButton=ui.Button(overlay, UiId.NavigationMap_Draw_CityButton, projects, x: width-118);
                ui.Label(cityButton, UiId.NavigationMap_Draw_Cityprojects, text["city.projects"]);
            }
        }

        void DistrictNames(Rect bounds,List<Rect> occupied)
        {
            // Place names along the outside edge of each district, leaving entrances visible.
            var anchors=new[]{
                new Vector3(0,0,-23),new Vector3(0,0,9),new Vector3(-35,0,9),
                new Vector3(0,0,57),new Vector3(-33,0,-28)
            };
            float scale=Mathf.Clamp(bounds.width/880f,.78f,1);
            for(int i=0;i<anchors.Length;i++){
                var d=city.State.districts[i];
                bool open=i<city.Open;
                string name=text["civic.area"+i];
                var label=ui.Label(overlay, UiId.NavigationMap_DistrictNames_Label, name);
                float nameWidth=Mathf.Clamp(label.preferredWidth+8,65,205);
                float w=nameWidth+(open?78:22);
                var size=new Vector2(w,42)*scale;
                var origin=Project(anchors[i]);
                var point=LabelPosition(origin,size,bounds,occupied);
                occupied.Add(new Rect(point-size*.5f-Vector2.one*3,size+Vector2.one*6));
                var badge=ui.Icon(overlay, UiId.NavigationMap_DistrictNames_Badge, x: point.x, y: point.y, width: w).rectTransform;
                badge.name="District "+i;
                badge.localScale=Vector3.one*scale;
                label.rectTransform.SetParent(badge,false);
                label.color=HudFactory.Ink;
                if(label.TryGetComponent<Outline>(out var outline)) outline.enabled=false;
                label.rectTransform.sizeDelta=new Vector2(nameWidth,32);
                label.rectTransform.anchoredPosition=new Vector2(open?-28:0,0);
                if(!open) continue;
                string status=(d.broken?"!":"")+CityPanel.Percent(Mathf.FloorToInt(d.anger),city.Trend(i));
                ui.Label(badge, UiId.NavigationMap_DistrictNames_Label2, status, x: w*.5f-37).color=d.broken || d.anger>=city.Plan.warning ?
                    warning : d.anger>=city.Plan.complaints ? HudFactory.Ochre : good;
            }
        }

        static Vector2 LabelPosition(Vector2 origin,Vector2 size,Rect bounds,List<Rect> occupied)
        {
            var half=size*.5f;
            var best=origin;
            float score=float.MaxValue;
            for(int y=-9;y<=9;y++)
            for(int x=-5;x<=5;x++){
                var point=new Vector2(Mathf.Clamp(origin.x+x*22,bounds.xMin+half.x+4,bounds.xMax-half.x-4),
                    Mathf.Clamp(origin.y+y*18,bounds.yMin+half.y+4,bounds.yMax-half.y-66));
                float cost=(point-origin).sqrMagnitude;
                if(cost>=score) continue;
                var rect=new Rect(point-half,size);
                foreach(var other in occupied) if(rect.Overlaps(other)) cost+=100000;
                if(cost<score){best=point;score=cost;}
            }
            return best;
        }

        void Goods(Transform row,CityNavigation.Place p,float center)
        {
            if (p.Id==Stop.Carousel){
                if(nav.SeatsLeft>0) ui.Item(row, UiId.NavigationMap_Goods_Item, Cargo.Block, x: center-32);
                var count=ui.Label(row, UiId.NavigationMap_Goods_Count, $"{nav.InstalledSeats}/{nav.InstalledSeats+nav.SeatsLeft}", x: center+(nav.SeatsLeft>0 ? 14 : 0));
                if(nav.SeatsLeft==0) count.color=good;
            }
            else if (p.Counter==null && p.Goods.Length==2)
            {
                ui.Item(row, UiId.NavigationMap_Goods_Item2, p.Goods[0], x: center-32);
                ui.Label(row, UiId.NavigationMap_Goods_Label, "→", x: center);
                ui.Item(row, UiId.NavigationMap_Goods_Item3, p.Goods[1], x: center+32);
            }
            else for(int j=0;j<p.Goods.Length;j++)
                ui.Item(row, UiId.NavigationMap_Goods_Item4, p.Goods[j], x: center+(j-(p.Goods.Length-1)*.5f)*31);
        }
    }
}
