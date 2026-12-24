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

        void Embankment()
        {
            Slab(0x36bcea,-12,-24,77,11,-.041f);
            Slab(0x36bcea,-22,-14,4,11,-.025f);
            for(int j=0;j<26;j++)
            {
                float x=-47+j*2.65f;
                Slab(0x75def8,x,-28.7f+.27f*Mathf.Sin(j*11),.61f,.11f,-.022f);
                if(j%3==0) Tree(x,-31+.6f*Mathf.Cos(j*4),.77f);
                else Bush(x,.02f,-30.4f,.73f,j%2==0?green:leaf);
            }
            for(int j=0;j<6;j++) Tree(-81,-23+j*5,.95f);
            Slab(0x36bcea,-49,-19,2,19,-.03f);
        }

        void Plaza()
        {
            B(0x36bcea,0,-.05f,-2,28,.02f,17);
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
            B(ivory,0,0,0,5.5f,3.35f,3.1f);
            B(navy,0,.09f,-1.58f,3.65f,2.74f,.16f);
            for(int i=0;i<9;i++) B(0x3184e4,0,.12f+i*.28f,-1.7f,3.25f,.247f,.12f);
            for(int i=0;i<4;i++) B(0x95efff,(i-1.5f)*.72f,1.86f,-1.78f,.53f,.35f,.08f);
            foreach(int s in new[]{-1,1})
            {
                B(0x276dd2,s*1.42f,3.25f,0,3.13f,.25f,3.64f,0,-s*17);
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
            var start=plan.Point(0);
            Slab(asphalt,start.x-5.35f,start.z,10.8f,5.42f,.096f);
            Slab(ivory,start.x-5.35f,start.z-2.56f,10.8f,.13f,.114f);
            for(int i=0;i<6;i++) Slab(gold,start.x-1.5f-i*1.65f,start.z,.85f,.15f,.119f);
            for(int i=1;i<plan.route.Length-3;i++)
            {
                Vector3 a=plan.Point(i-1), b=plan.Point(i), mid=(a+b)/2;
                var dir=(b-a).normalized;
                float len=Vector3.Distance(a,b);
                float yaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
                B(navy,mid.x,-.5f,mid.z,5.7f,.58f,len+.8f,yaw);
                Slab(asphalt,mid.x,mid.z,5.42f,len+.92f,.098f+i*.0007f,yaw);
                for(float t=.48f;t<len;t+=1.94f)
                {
                    var center=a+dir*t;
                    Slab(gold,center.x,center.z,.15f,1,.134f,yaw);
                    if (t>3 && ((int)t)%8<2)
                        foreach(int s in new[]{-1,1})
                        {
                            var tip=center+Vector3.Cross(Vector3.up,dir)*s*.24f;
                            Slab(gold,tip.x,tip.z,.14f,.74f,.135f,yaw-s*42);
                        }
                }
                if(i<=2) continue;
                foreach(int s in new[]{-1,1})
                {
                    var edge=mid+Vector3.Cross(Vector3.up,dir)*s*2.58f;
                    Slab(ivory,edge.x,edge.z,.1f,len+.3f,.13f,yaw);
                    if(len<8)continue;
                    B(0xb7c4d5,edge.x,.14f,edge.z,.22f,.38f,len,yaw);
                    for(float t=1;t<len;t+=5)
                    {
                        var post=edge+dir*(t-len/2);
                        B(ivory,post.x,.14f,post.z,.38f,.66f,.38f);
                        B(gold,post.x,.8f,post.z,.38f,.08f,.38f);
                    }
                }
            }
        }
    }
}
