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
        readonly Color warning=new Color32(255,104,85,255);
        readonly Color good=new Color32(146,252,161,255);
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
            if (reason!=null) { notice.text=text[reason]; notice.color=Color.yellow; return; }
            if (p!=null && nav.Broken(p))
            {
                close();
                repair(p.Area);
                return;
            }
            nav.Choose(p);
            close();
        }

        Vector2 Project(Vector3 pos)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay,camera.WorldToScreenPoint(pos),null,out var at);
            return at;
        }

        public void Draw(UnityAction projects, UnityAction<bool> showRequirements, UnityAction requests)
        {
            var size=overlay.rect.size;
            bool portrait=size.y>size.x;
            float scale=Mathf.Min(1, size.y/690f);
            float width=portrait ? size.x : size.x-348*scale;
            float height=portrait ? size.y-450 : size.y;
            var center=new Vector2((width-size.x)/2,(size.y-height)/2);
            float units=Mathf.Max(152/width,100/height);
            var canvas=overlay.GetComponentInParent<Canvas>();
            camera.transform.rotation=Quaternion.Euler(65,0,0);
            camera.orthographicSize=units*Screen.height/(2*canvas.scaleFactor);
            var offset=center+(Screen.safeArea.center-new Vector2(Screen.width,Screen.height)*.5f)/canvas.scaleFactor;
            camera.transform.position=new Vector3(12,0,15)-camera.transform.forward*85
                -units*(camera.transform.right*offset.x+camera.transform.up*offset.y);

            var list=ui.Icon(overlay,Glyph.Plate,portrait ? 0 : width/2,portrait ? -height/2 : 0,
                portrait ? size.x : 348,portrait ? 450 : 690).rectTransform;
            list.localScale=Vector3.one*scale;
            float top=list.rect.height/2;
            ui.Label(list,text["nav.title"],-23,top-33,250,45,28);
            var exit=ui.Button(list,Vector2.one,-39,-34,54,50,close);
            ui.Icon(exit,Glyph.Close,0,0,28,28);
            notice=ui.Label(list,nav.Driving ? text["nav.driving"] :
                nav.Selected==null ? text["nav.choose"] : text[nav.Selected.Name],0,-top+94,list.rect.width-30,54,19);
            var reset=ui.Button(list,new Vector2(.5f,0),0,39,268,54,()=>Choose(null));
            ui.Label(reset,text["nav.auto"],0,0,240,44,22);

            float rowWidth=portrait ? size.x/2-18 : 322;
            var pins=new Vector2[nav.Places.Length];
            var player=Project(nav.Player);
            ui.Icon(overlay,Glyph.Circle,player.x,player.y,30,30);
            ui.Icon(overlay,Glyph.Circle,player.x,player.y,21,21).color=good;
            for(int i=0;i<nav.Places.Length;i++)
            {
                var p=nav.Places[i];
                if (p.Id==Stop.Festival && !city.Festival) continue;
                bool locked=nav.Locked(p)!=null;
                bool broken=nav.Broken(p);
                var tint=broken ? warning : locked ? Color.gray : nav.Selected==p ? good : Color.white;
                float x=portrait ? (i%2==0 ? -1 : 1)*size.x/4 : 0;
                float step=portrait || !city.Festival ? 45 : 41;
                float y=top-88-(portrait ? i/2 : i)*step;
                var row=ui.Button(list,HudFactory.Center,x,y,rowWidth,step-1,()=>Choose(p),
                    nav.Selected==p ? Glyph.Blue : Glyph.Plate);
                string mark=(i+1).ToString();
                ui.Label(row,mark,-rowWidth/2+24,0,36,38,20).color=tint;
                ui.Label(row,(broken ? "! " : "")+text[p.Name],-32,0,rowWidth-161,39,19).color=tint;
                if (locked)
                    ui.Label(row,text["nav.locked"],rowWidth/2-60,0,102,36,16).color=Color.gray;
                else if (broken)
                    ui.Label(row,text["nav.repair"],rowWidth/2-60,0,102,36,17).color=warning;
                else Goods(row,p,rowWidth/2-58);

                var at=Project(p.At);
                float pin=Mathf.Min(46,width*.066f,height*.08f);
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
                if (at!=origin)
                {
                    var line=ui.Rect(overlay,"Leader",HudFactory.Center,(at.x+origin.x)/2,(at.y+origin.y)/2,
                        (at-origin).magnitude,3);
                    line.localRotation=Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.right,at-origin));
                    line.gameObject.AddComponent<Image>().raycastTarget=false;
                }
                var button=ui.Button(overlay,HudFactory.Center,at.x,at.y,pin,pin,()=>Choose(p),
                    locked || broken ? Glyph.Plate : Glyph.Blue);
                ui.Label(button,mark,0,0,pin-3,pin-3,21).color=tint;
            }

            void East(bool airport)
            {
                var point=Project(nav.EastCenter(airport));
                bool locked=!nav.EastOpen(airport);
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
                if(locked) ui.Label(button,text["east.how"],0,-14*scale,140*scale,28*scale,16).color=Color.yellow;
            }
            East(true);
            East(false);
            float w=width/ResidentState.Areas;
            for(int i=0;i<ResidentState.Areas;i++)
            {
                var d=city.State.districts[i];
                bool open=i<city.Open;
                var badge=ui.Icon(overlay,Glyph.Plate,center.x+(i-2)*w,center.y-height/2+35,w-4,64).rectTransform;
                ui.Label(badge,text["civic.area"+i],0,12,w-10,28,18);
                string status=!open ? "—" : (d.broken ? "! " : "")+Mathf.FloorToInt(d.anger)+"%";
                ui.Label(badge,status,0,-13,w-10,26,19).color=!open ? Color.gray :
                    d.broken || d.anger>=city.Plan.warning ? warning : d.anger>=city.Plan.complaints ? Color.yellow : good;
            }
            float requestWidth=Mathf.Clamp(width-242,130,240);
            var board=ui.Button(overlay,Vector2.up,requestWidth/2+6,-34,requestWidth,56,requests);
            var title=ui.Label(board,text["jobs.title"],0,0,requestWidth-10,44,20);
            if(city.Requests.HasReward) title.color=Color.yellow;
            if (projects!=null)
            {
                var cityButton=ui.Button(overlay,Vector2.up,width-118,-34,224,56,projects);
                ui.Label(cityButton,text["city.projects"],0,0,208,48,20);
            }
        }

        void Goods(Transform row,CityNavigation.Place p,float center)
        {
            if (p.Counter==null && p.Goods.Length==2)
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
