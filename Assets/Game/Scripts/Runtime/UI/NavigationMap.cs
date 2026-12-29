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

            var list=ui.Icon(overlay,Glyph.Ice,portrait ? 0 : width/2,portrait ? -height/2 : 0,
                portrait ? size.x : 348,portrait ? 450 : 690).rectTransform;
            list.localScale=Vector3.one*scale;
            float top=list.rect.height/2;
            ui.Icon(list,Glyph.Navy,0,top-33,list.rect.width,66);
            ui.Label(list,text["nav.title"],-23,top-33,250,45,28).color=Color.white;
            var exit=ui.Button(list,Vector2.one,-39,-34,54,50,close,Glyph.Coral);
            ui.Icon(exit,Glyph.Close,0,0,28,28);
            notice=ui.Label(list,nav.Driving ? text["nav.driving"] :
                nav.Selected==null ? text["nav.choose"] : text[nav.Selected.Name],0,-top+94,list.rect.width-30,54,19);
            var reset=ui.Button(list,new Vector2(.5f,0),0,39,268,54,()=>Choose(null));
            ui.Label(reset,text["nav.auto"],0,0,240,44,22);

            float rowWidth=portrait ? size.x/2-18 : 322;
            var pins=new Vector2[nav.Places.Length];
            var player=Project(nav.Player);
            var occupied=new List<Rect>();
            void Reserve(Vector2 point,float w,float h)=>occupied.Add(new Rect(point-new Vector2(w,h)*.5f,new Vector2(w,h)));
            Reserve(player,34,34);
            ui.Icon(overlay,Glyph.Circle,player.x,player.y,30,30);
            ui.Icon(overlay,Glyph.Circle,player.x,player.y,21,21).color=good;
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
                var row=ui.Button(list,HudFactory.Center,x,y,rowWidth,step-1,()=>Choose(p),
                    nav.Selected==p ? Glyph.Work : Glyph.Plate);
                string mark=(i+1).ToString();
                ui.Label(row,mark,-rowWidth/2+24,0,36,38,20).color=tint;
                ui.Label(row,(broken ? "! " : "")+text[p.Name],-32,0,rowWidth-161,39,19).color=tint;
                if (locked)
                    ui.Label(row,text["nav.locked"],rowWidth/2-60,0,102,36,16).color=Color.gray;
                else if (broken)
                    ui.Label(row,text["nav.repair"],rowWidth/2-60,0,102,36,17).color=warning;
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
                    var line=ui.Rect(overlay,"Leader",HudFactory.Center,(at.x+origin.x)/2,(at.y+origin.y)/2,
                        (at-origin).magnitude,3);
                    line.localRotation=Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.right,at-origin));
                    line.gameObject.AddComponent<Image>().raycastTarget=false;
                }
                var button=ui.Button(overlay,HudFactory.Center,at.x,at.y,pin,pin,()=>Choose(p),
                    locked || broken ? Glyph.Plate : Glyph.Navy);
                ui.Label(button,mark,0,0,pin-3,pin-3,21).color=locked || broken ? tint : Color.white;
            }

            void East(bool airport)
            {
                var point=Project(nav.EastCenter(airport));
                bool locked=!nav.EastOpen(airport);
                Reserve(point,150*scale,(locked?72:46)*scale);
                var button=ui.Button(overlay,HudFactory.Center,point.x,point.y,150*scale,(locked?72:46)*scale,()=>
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
                },locked ? Glyph.Plate : Glyph.Blue);
                ui.Label(button,text[airport?"scrap.airport":"scrap.yard"],0,locked?13*scale:0,140*scale,34*scale,18);
                if(locked) ui.Label(button,text["east.how"],0,-14*scale,140*scale,28*scale,16).color=HudFactory.Ochre;
            }
            East(true);
            East(false);
            var mapBounds=new Rect(center-new Vector2(width,height)*.5f,new Vector2(width,height));
            DistrictNames(mapBounds,occupied);
            float requestWidth=Mathf.Clamp(width-242,130,240);
            var board=ui.Button(overlay,Vector2.up,requestWidth/2+6,-34,requestWidth,56,requests,Glyph.Work);
            var title=ui.Label(board,text["jobs.title"],0,0,requestWidth-10,44,20);
            if(city.Requests.HasReward) title.color=HudFactory.Ochre;
            if (projects!=null)
            {
                var cityButton=ui.Button(overlay,Vector2.up,width-118,-34,224,56,projects,Glyph.Work);
                ui.Label(cityButton,text["city.projects"],0,0,208,48,20);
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
                var label=ui.Label(overlay,name,0,0,230,30,19);
                float nameWidth=Mathf.Clamp(label.preferredWidth+8,65,205);
                float w=nameWidth+(open?78:22);
                var size=new Vector2(w,42)*scale;
                var origin=Project(anchors[i]);
                var point=LabelPosition(origin,size,bounds,occupied);
                occupied.Add(new Rect(point-size*.5f-Vector2.one*3,size+Vector2.one*6));
                var badge=ui.Icon(overlay,Glyph.Plate,point.x,point.y,w,42).rectTransform;
                badge.name="District "+i;
                badge.localScale=Vector3.one*scale;
                label.rectTransform.SetParent(badge,false);
                label.color=HudFactory.Ink;
                if(label.TryGetComponent<Outline>(out var outline)) outline.enabled=false;
                label.rectTransform.sizeDelta=new Vector2(nameWidth,32);
                label.rectTransform.anchoredPosition=new Vector2(open?-28:0,0);
                if(!open) continue;
                string status=(d.broken?"!":"")+CityPanel.Percent(Mathf.FloorToInt(d.anger),city.Trend(i));
                ui.Label(badge,status,w*.5f-37,0,64,32,18).color=d.broken || d.anger>=city.Plan.warning ?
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
                if(nav.SeatsLeft>0) ui.Item(row,Cargo.Block,center-32,0,31);
                var count=ui.Label(row,$"{nav.InstalledSeats}/{nav.InstalledSeats+nav.SeatsLeft}",
                    center+(nav.SeatsLeft>0 ? 14 : 0),0,60,33,20);
                if(nav.SeatsLeft==0) count.color=good;
            }
            else if (p.Counter==null && p.Goods.Length==2)
            {
                ui.Item(row,p.Goods[0],center-32,0,31);
                ui.Label(row,"→",center,0,29,34,21);
                ui.Item(row,p.Goods[1],center+32,0,31);
            }
            else for(int j=0;j<p.Goods.Length;j++)
                ui.Item(row,p.Goods[j],center+(j-(p.Goods.Length-1)*.5f)*31,0,31);
        }
    }
}
