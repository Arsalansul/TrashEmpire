using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TrashEmpire
{
    public partial class DistrictBuilder
    {
        [MenuItem("Trash Empire/Refresh industrial district")]
        public static void BuildIndustry()
        {
            var current = SceneManager.GetActiveScene();
            if (Application.isPlaying || current.path!=Dir+"Scenes/City.unity" || current.isDirty)
                throw new System.InvalidOperationException("Open the saved City scene first");
            var b = new DistrictBuilder { scene=current, mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Art/Materials/Daylight.mat") };
            var c = AssetDatabase.LoadAssetAtPath<ShiftConfig>(Dir+"Configs/Shift.asset");
            b.Redraw("Playground paths",()=>b.YardGround(c.playground));
            b.Redraw("Canal",b.CanalGround);
            b.Redraw("Orchard 00",()=>b.DrawOrchard(0));
            b.Redraw("Glass sorter",()=>b.Station(c.factory,false));
            b.Redraw("Crate molder",()=>b.Station(c.factory,true));
            var parent = GameObject.Find("Environment").transform;
            var folder = parent.Find("05 Industrial park");
            if (!folder)
            {
                folder = new GameObject("05 Industrial park").transform;
                folder.SetParent(parent,false);
            }
            void Add(string key,Vector3 at,System.Action draw)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(key));
                if (asset) b.Redraw(key,draw);
                else asset = b.Module(key,draw);
                if (folder.Find(key)) return;
                var item = (GameObject)PrefabUtility.InstantiatePrefab(asset,folder);
                item.transform.localPosition=at;
                item.isStatic=true;
                PrefabUtility.RecordPrefabInstancePropertyModifications(item.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            }
            Add("South embankment",Vector3.zero,b.Embankment);
            Add("Industrial plaza",P(-35,0,-17),b.Plaza);
            Add("Dispatch garage",P(-41.6f,0,-14.8f),b.Garage);
            Add("Freight bypass",Vector3.zero,()=>b.Bypass(c.delivery));
            Add("Freight pallets",P(-45,0,-12),b.Pallets);
            Add("Depot crossing",P(-35.5f,0,-20),b.LoadingPad);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(current);
            EditorSceneManager.SaveScene(current);
        }

        [MenuItem("Trash Empire/Refresh streets and landscaping")]
        public static void RefreshStreets()
        {
            if (Application.isPlaying) return;
            var b = new DistrictBuilder { mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Art/Materials/Daylight.mat") };
            var c = AssetDatabase.LoadAssetAtPath<ShiftConfig>(Dir+"Configs/Shift.asset");
            b.Redraw("Canal",b.CanalGround);
            b.Redraw("Playground paths",()=>b.YardGround(c.playground));
            b.Redraw("South embankment",b.Embankment);
            b.Redraw("Industrial plaza",b.Plaza);
            b.Redraw("Freight bypass",()=>b.Bypass(c.delivery));
            b.Redraw("Salvage court",b.SalvageFloor);
            AssetDatabase.SaveAssets();
        }

        void Embankment()
        {
            Slab(0x86c74b,-13,-24,79,11,-.041f);
            Slab(lawn,-22,-14,4,11,-.025f);
            for(int j=0;j<26;j++)
            {
                float x=-47+j*2.65f;
                Bush(x,0,-29.5f+.3f*Mathf.Sin(j*11),.61f,leaf);
                if(j%3==0) Tree(x,-31+.6f*Mathf.Cos(j*4),.77f);
                else Bush(x,.02f,-30.4f,.73f,j%2==0?green:leaf);
            }
            for(int j=0;j<6;j++) Tree(-49,-25+j*4,.95f);
            for(int i=0;i<12;i++) Bush(-47.4f,0,-26+i*1.28f,.8f,leaf);
            for(int i=0;i<5;i++) B(i%2==0?gold:ink,-46.36f,.09f,-26+i, .35f,.66f,1);
            for(int i=0;i<4;i++) Bush(-22,0,-12.2f-i,.55f,leaf);
        }

        void Plaza()
        {
            B(navy,0,-.18f,-1,23,.21f,15);
            Slab(0xb7b7b2,0,-1,22.6f,14.6f,.052f);
            for (int x=-5;x<=5;x++) for (int z=-3;z<=2;z++)
                Slab((x+z)%2==0?0xc6c9ca:0xced0ce,x*2,z*2+1,1.96f,1.96f,.059f);
            Slab(paving,13,.35f,5,2.55f,.08f);
            for(int i=0;i<7;i++) Slab(ivory,11.25f+i*.51f,.35f,.29f,2.25f,.094f);
            foreach(int s in new[]{-1,1})
            {
                B(navy,13,.1f,.35f+s*1.32f,4,.23f,.15f);
                for(int j=0;j<11;j++) B(gold,13+(j-5)*.38f,.33f,.35f+s*1.32f,.22f,.03f,.16f);
                for(int i=-8;i<12;i++)
                    if (s<0 || i< -2 || i>3) Slab(i%2==0?gold:dark,s*10.9f,i*.5f,.33f,.5f,.111f);
                B(navy,s*10.35f,.08f,5.2f,.14f,3,.14f);
                B(gold,s*10.35f,3,5.2f,.46f,.16f,.46f);
                B(ivory,s*10.35f,3.16f,5.2f,.42f,.34f,.42f);
            }
            for(int i=-22;i<=22;i++)
            {
                if (i<5 || i>10) Slab(i%2==0?gold:dark,i*.49f,5.95f,.5f,.35f,.115f);
                if (Mathf.Abs(i)>3) Slab(ivory,i*.47f,-4.04f,.29f,.09f,.121f);
            }
            for(int i=0;i<7;i++) Slab(gold,3.65f,6.42f-i*.76f,.14f,.48f,.121f);
            for(int i=0;i<3;i++) Slab(gold,3.65f-i*.49f,1.25f,.32f,.14f,.121f);
        }

        void Garage()
        {
            Block(0,0,5.5f,3.5f,3.1f);
            BayLights(0,2.92f,-1.72f,1.25f);
            B(navy,0,4.05f,0,.35f,.22f,3.76f);
            for(int i=-2;i<=2;i++)
                foreach(int side in new[]{-1,1})
                    B(0x469ae9,side*1.42f,3.72f,i*.75f,3.13f,.1f,.1f,0,-side*17);
            B(0xc65c40,0,0,0,5.5f,3.13f,3.1f);
            Face(0xc65c40,P(-2.75f,3.12f,-1.55f),P(0,3.96f,-1.55f),P(2.75f,3.12f,-1.55f));
            foreach(int s in new[]{-1,1}){
                for(int i=0;i<5;i++)
                    C(i%2==0?0xd9462a:snow,1.25f+s*.64f,3.06f+i*.76f,.95f,.49f-i*.035f,.76f,.455f-i*.035f,10);
                C(ink,1.25f+s*.64f,6.86f,.95f,.34f,.12f,.34f);
                B(gold,s*1.87f,0,-1.72f,.2f,2.97f,.22f);
                B(ink,s*2.31f,.32f,-1.56f,.65f,1.85f,.12f);
                for(int j=0;j<3;j++) B(blue,s*2.31f,.44f+j*.55f,-1.64f,.51f,.44f,.09f);
            }
            B(gold,0,2.75f,-1.74f,3.8f,.31f,.24f);
            for(int i=-4;i<=4;i++) B(ink,i*.4f,2.76f,-1.88f,.17f,.27f,.07f,0,-29);
            RecycleMark(P(-1.33f,3.95f,-.38f),Quaternion.Euler(0,0,17)*Quaternion.Euler(90,0,0),1.14f);
            B(navy,0,.09f,-1.58f,3.65f,2.74f,.16f);
            for(int i=0;i<9;i++) B(0x4c5c73,0,.12f+i*.28f,-1.7f,3.25f,.247f,.12f);
            for(int i=0;i<4;i++) B(0x95efff,(i-1.5f)*.72f,1.86f,-1.78f,.53f,.35f,.08f);
            foreach(int s in new[]{-1,1})
            {
                B(navy,s*1.42f,3.46f,0,3.13f,.25f,3.64f,0,-s*17);
                B(gold,s*2.24f,.04f,-1.65f,.3f,1.37f,.33f);
                for(int k=0;k<3;k++) B(navy,s*2.24f,.23f+k*.41f,-1.65f,.34f,.18f,.34f);
                B(navy,s*2.24f,2.33f,-1.63f,.5f,.5f,.28f);
                B(0xffdf75,s*2.24f,2.42f,-1.8f,.34f,.32f,.12f);
                Slab(ivory,s*1.72f,-3.72f,.11f,3.7f,.09f);
            }
            for(int i=-2;i<=2;i++) Slab(ivory,i*.58f,-3.7f,.24f,2.6f,.105f,22);
        }

        void Pallets()
        {
            for (int i=0;i<3;i++)
            {
                float x=i==1?1:0, y=i==2?.92f:0;
                B(wood,x,y,.1f,.96f,.14f,.95f);
                B(0xd68939,x,y+.14f,.1f,.87f,.78f,.87f);
                foreach (int s in new[]{-1,1}) B(0xffcf69,x+s*.26f,y+.14f,.1f,.08f,.8f,.89f);
            }
            Block(.5f,.1f,2,1.9f,1);
        }

        void LoadingPad()
        {
            Slab(navy,0,0,5.8f,1.86f,.097f);
            for(int i=-5;i<=5;i++) Slab(gold,i*.46f,0,.24f,1.65f,.111f,28);
            for(int i=0;i<3;i++) Slab(gold,0,1.4f+i*.47f,.18f,.29f,.112f);
            foreach(int s in new[]{-1,1}) Slab(ivory,s*.31f,0,.86f,.2f,.135f,-s*40);
        }

        void Bypass(DeliveryPlan plan)
        {
            // Join the freight lane to the through street at a single T junction.
            int bend=1;
            while(bend<plan.route.Length-1 && plan.Point(bend).x>=plan.Point(bend-1).x) bend++;
            float street=plan.Point(plan.route.Length-4).z;
            const float half=2.7f;
            var points=new System.Collections.Generic.List<Vector3>();
            points.Add(P(-46,plan.roadHeight,plan.Point(0).z));
            for(int i=0;i<bend-1;i++) points.Add(plan.Point(i));
            float junction=points[points.Count-1].x;
            points.Add(P(junction,plan.roadHeight,street-half));
            Vector3 Edge(int i,float width,float height)
            {
                var a=points[Mathf.Max(0,i-1)];
                var b=points[Mathf.Min(points.Count-1,i+1)];
                var here=points[i];
                var before=(here-a).normalized;
                var after=(b-here).normalized;
                var normal=Vector3.Cross(Vector3.up,(before+after).normalized);
                var tangent=i==0 ? after : before;
                var corner=normal*(width/Vector3.Dot(normal,Vector3.Cross(Vector3.up,tangent)));
                return P(here.x+corner.x,height,here.z+corner.z);
            }
            for(int i=1;i<points.Count;i++)
            {
                void Ribbon(int color,float lo,float hi,float y)
                {
                    Face(color,Edge(i-1,lo,y),Edge(i,lo,y),Edge(i,hi,y),Edge(i-1,hi,y));
                }
                Ribbon(asphalt,-half,half,.104f);
                foreach(int sign in new[]{-1,1})
                {
                    float side=sign*(half-.16f);
                    Ribbon(ivory,side-.055f,side+.055f,.115f);
                    Ribbon(0x49506a,side-.14f,side+.14f,.108f);
                }
                var a=points[i-1];
                var dir=(points[i]-a).normalized;
                float len=Vector3.Distance(a,points[i]);
                float yaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
                int count=Mathf.Max(1,Mathf.RoundToInt(len/2));
                for(int j=0;j<count;j++)
                {
                    var center=a+dir*(len*(j+.5f)/count);
                    if (i==points.Count-1 && center.z>street-5.5f) continue;
                    Slab(gold,center.x,center.z,.15f,.9f,.134f,yaw);
                    if (len>10 && j%4==2)
                        foreach(int sign in new[]{-1,1})
                        {
                            var tip=center+Vector3.Cross(Vector3.up,dir)*sign*.24f;
                            Slab(gold,tip.x,tip.z,.14f,.74f,.135f,yaw-sign*42);
                        }
                }
            }
            const float marketEdge=19.2f, yardEdge=37;
            float middle=(marketEdge+yardEdge)*.5f;
            Slab(asphalt,middle,street,yardEdge-marketEdge,half*2,.119f);
            Slab(ivory,middle,street+half-.14f,yardEdge-marketEdge,.12f,.127f);
            foreach(int sign in new[]{-1,1})
            {
                float end=sign<0?marketEdge:yardEdge;
                float corner=junction+sign*half;
                Slab(ivory,(end+corner)/2,street-half+.14f,Mathf.Abs(end-corner),.12f,.127f);
                for(int i=0;i<5;i++)
                    Slab(ivory,junction+sign*(3.4f+i*.35f),street,.21f,4.65f,.131f);
                for(int i=0;i<(sign<0?1:3);i++) Slab(ivory,junction+sign*(6+i*1.78f),street,.83f,.11f,.131f);
                Lamp(junction+sign*3.4f,street+3.3f);
                Flowers(junction+sign*5,street+3.3f,false);
            }
            for(int i=0;i<8;i++)
                Slab(ivory,junction-2.1f+i*.6f,street-4,.36f,1.55f,.121f);
        }
    }
}
