using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    // Anchored at the worker's feet, independent of the world-space damage markers.
    internal sealed class RepairIndicator
    {
        readonly RectTransform root, panel, tool, check;
        public RectTransform Panel => panel;
        readonly RepairRing ring;
        readonly RectTransform ground;
        readonly Canvas hud;
        readonly Text title, hint;
        readonly GameText text;
        float remaining;
        bool warned;
        (int seconds,bool edge,bool rebuild,bool docked,bool russian) shown;

        public RepairIndicator(HudFactory ui,Transform parent,GameText text)
        {
            this.text=text;
            root=ui.Rect(parent,"Repair indicator",HudFactory.Center,0,0,0,0);
            hud=parent.GetComponentInParent<Canvas>();
            ground=ui.Rect(null,"Repair ground",HudFactory.Center,0,0,112,112);
            var canvas=ground.gameObject.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.WorldSpace;
            ground.rotation=Quaternion.Euler(90,0,0);
            ring=ui.Rect(ground,"Repair progress",HudFactory.Center,0,0,112,112).gameObject.AddComponent<RepairRing>();
            ring.Bind(root,canvas);
            ring.raycastTarget=false;
            panel=ui.Icon(root,Glyph.Navy,0,0,257,79).rectTransform;
            tool=ui.Icon(panel,Glyph.Wrench,-95,0,44,44).rectTransform;
            title=ui.Label(panel,"",24,14,192,37,24);
            hint=ui.Label(panel,"",24,-14,194,29,17);
            check=ui.Icon(root,Glyph.Circle,0,82,52,52).rectTransform;
            check.GetComponent<Image>().color=new Color32(0,164,84,255);
            ui.Label(check,"✓",0,2,51,50,36).color=Color.white;
            root.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            if(ground) Object.Destroy(ground.gameObject);
        }

        public void Place(Camera camera,Vector3 world)
        {
            ground.position=new Vector3(world.x,.09f,world.z);
            ground.localScale=Vector3.one*(2*camera.orthographicSize*hud.scaleFactor/camera.pixelHeight);
        }

        public void Complete()=>remaining=1;

        public void Track(CityUpkeep city,Rect bounds,float top,Vector2 feet,bool driving)
        {
            if(city.Work>0 && city.Target>=0){
                remaining=0;
                int i=city.Target;
                float distance=city.RepairDistance;
                warned=!driving && distance>=city.Plan.repairRadius*(warned ? .75f : .8f);
                int seconds=Mathf.Max(1,Mathf.CeilToInt(city.Duration(i)-city.Work));
                Draw(bounds,top,feet,city.RepairProgress,seconds,warned,city.State.districts[i].ruined,driving);
                return;
            }
            warned=false;
            if(remaining>0){
                Draw(bounds,top,feet,1,0,false,false,false);
                remaining-=Time.deltaTime;
                return;
            }
            if(root.gameObject.activeSelf) root.gameObject.SetActive(false);
        }

        void Draw(Rect bounds,float top,Vector2 feet,float progress,int seconds,bool edge,bool rebuild,bool docked)
        {
            if(!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            root.anchoredPosition=feet;
            bool done=seconds==0;
            ring.SetProgress(progress,edge,done);
            if(panel.gameObject.activeSelf==done) panel.gameObject.SetActive(!done);
            if(check.gameObject.activeSelf!=done) check.gameObject.SetActive(done);
            if(done){
                check.localScale=Vector3.one*(1+.15f*Mathf.Sin(Mathf.Clamp01((1-remaining)*4)*Mathf.PI));
                return;
            }

            float side=feet.x>bounds.center.x ? -1 : 1;
            float y=Mathf.Clamp(feet.y+41,bounds.yMin+164,top-45);
            panel.anchoredPosition=new Vector2(side*201,y-feet.y);
            tool.localRotation=Quaternion.Euler(0,0,Mathf.Sin(Time.time*9)*17);
            var state=(seconds,edge,rebuild,docked,text.Russian);
            if(shown==state) return;
            shown=state;
            string label=rebuild ? (text.Russian?"Стройка":"Rebuild") : text["nav.repair"];
            title.text=label+" · "+seconds+(text.Russian?" с":" s");
            hint.color=edge ? RepairRing.Amber : RepairRing.Mint;
            hint.text=docked ? (text.Russian?"Во время разгрузки":"While unloading") :
                edge ? (text.Russian?"Ближе к центру!":"Move to the center!") :
                text.Russian?"Оставайтесь в круге":"Stay in the circle";
        }
    }
}
