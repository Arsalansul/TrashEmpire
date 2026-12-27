using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TrashEmpire
{
    public partial class DistrictBuilder
    {
        const int steel=0x8797a6, ink=0x26344a, snow=0xf2f6ff, azure=0x2981df, lemon=0xffd331;
        [MenuItem("Trash Empire/Refresh salvage cargo")]
        public static void BuildSalvageCargo()
        {
            var b=new DistrictBuilder { mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Art/Materials/Daylight.mat") };
            var config=AssetDatabase.LoadAssetAtPath<ShiftConfig>(Dir+"Configs/Shift.asset");
            var p=config.salvage;
            GameObject CargoPrefab(string label,System.Action draw)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(label))) b.Redraw(label,draw);
                return b.Module(label,draw);
            }
            p.tires=CargoPrefab("Tire bundle",() => {
                for(int i=0;i<4;i++) b.C(ink,0,i*.21f,0,.44f,.18f,.44f,12);
                b.C(steel,0,.81f,0,.25f,.02f,.25f,10);
                b.C(ink,0,.83f,0,.11f,.02f,.11f,8);
            });
            p.compacted=CargoPrefab("Pressed scrap",() => {
                for(int i=0;i<5;i++) b.B(i%2==0 ? steel : 0x995238,0,i*.15f,0,1.16f,.16f,.76f,i%2==0 ? 6 : -6);
                foreach(int side in new[]{-1,1}) b.B(ink,side*.34f,-.02f,0,.09f,.8f,.9f);
            });
            p.ingots=CargoPrefab("Metal ingots",() => {
                for(int row=0;row<3;row++)
                    for(int j=0;j<3-row;j++)
                    {
                        float x=(j-1+row*.5f)*.38f;
                        b.B(0x7895b2,x,row*.23f,0,.35f,.22f,.68f);
                        b.B(snow,x,row*.23f+.21f,0,.32f,.02f,.66f);
                    }
            });
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Trash Empire/Rebuild salvage districts")]
        public static void BuildSalvage()
        {
            var current=SceneManager.GetActiveScene();
            if(Application.isPlaying || current.path!=Dir+"Scenes/City.unity" || current.isDirty)
                throw new System.InvalidOperationException("Save and open City first.");
            var b=new DistrictBuilder { scene=current,mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Art/Materials/Daylight.mat") };
            b.SalvageLayout();
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(current);
        }

        void SalvageLayout()
        {
            var env=GameObject.Find("Environment").transform;
            var city=Object.FindFirstObjectByType<CityShift>();
            var plan=city.config.salvage;
            // Retain the original eastern roads, tree belts and service vehicles.
            foreach(var path in new[]{"Environment/03 Industrial estate","Environment/04 Airport",
                "Gameplay/Dismantling/Airliner","Gameplay/Pickups/Glass"})
            {
                var legacy=GameObject.Find(path);
                if(legacy) legacy.SetActive(false);
            }
            var service=GameObject.Find("Vehicles/Airport service");
            if(service)
            {
                service.transform.position=plan.Air(6,-13);
                PrefabUtility.RecordPrefabInstancePropertyModifications(service.transform);
            }
            Redraw("South embankment",Embankment);
            var pallets=env.Find("05 Industrial park/Freight pallets");
            if(pallets)
            {
                pallets.localPosition=P(-45,0,-12);
                PrefabUtility.RecordPrefabInstancePropertyModifications(pallets);
            }
            Transform District(string label,Vector3 pos)
            {
                var folder=env.Find(label);
                if(!folder) folder=new GameObject(label).transform;
                folder.SetParent(env,false);
                folder.localPosition=pos;
                return folder;
            }
            Transform parent=District("06 Auto salvage",plan.Yard(0,0));
            var generated=new System.Collections.Generic.Dictionary<string,GameObject>();
            GameObject Put(string key,float x,float z,System.Action draw,bool moving=false,float yaw=0,string label=null)
            {
                if(!generated.TryGetValue(key,out var prefab))
                {
                    prefab=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(key));
                    if(prefab) Redraw(key,draw);
                    else prefab=Module(key,draw);
                    generated.Add(key,prefab);
                }
                var t=parent.Find(label??key);
                if(!t)t=((GameObject)PrefabUtility.InstantiatePrefab(prefab,parent)).transform;
                t.name=label??key;
                t.localPosition=P(x,0,z);
                t.localRotation=Quaternion.Euler(0,yaw,0);
                t.gameObject.isStatic=!moving;
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject);
                return t.gameObject;
            }
            Put("Salvage court",0,0,SalvageFloor);
            city.salvageGate=Put("Salvage barrier",plan.gateX-plan.salvageCenter.x+.3f,0,SalvageGate,true,90);
            city.airGate=Put("Salvage barrier",0,-11.7f,SalvageGate,true,0,"Runway barrier");
            Put("Hydraulic baler",-8,8,Baler);
            Put("Scrap furnace",8,8,Furnace);
            Put("Restoration garage",-9,-8,()=>Shed(teal));
            Put("Metal exchange",11,-9,()=>Exchange(false));
            Put("Recovery truck",5,-9,Recovery,false,25);
            for(int j=0;j<3;j++)
                Put("Tire rack",-5+j*.94f,-9,Tires,false,0,"Tires "+j);
            city.wreckParts=new GameObject[12];
            for(int i=0;i<3;i++)
            {
                int color=new[]{0xd94835,azure,0x79ae31}[i];
                for(int j=0;j<4;j++)
                {
                    int part=j;
                    string key="Salvage "+new[]{"wheels","hood","cab","frame"}[j]+(j==0?"":" "+i);
                    city.wreckParts[i*4+j]=Put(key,(i-1)*7,0,()=>Wreck(color,part),true,32,"Wreck "+i+" section "+j);
                }
            }
            parent=District("07 Airport",plan.Air(0,0));
            Put("Airport apron",0,0,AirApron);
            Put("Air traffic control",12,11,Tower);
            Put("Maintenance hangar",12,2,()=>Shed(azure));
            Put("Air freight",12,-9,()=>Exchange(true));
            city.airParts=new GameObject[6];
            for(int i=0;i<6;i++)
            {
                int part=i;
                city.airParts[i]=Put("Airliner "+new[]{"port wing","starboard wing","tail","nose","aft cabin","forward cabin"}[i],
                    -1,0,()=>Airliner(part),true);
            }
            EditorUtility.SetDirty(city);
            PrefabUtility.RecordPrefabInstancePropertyModifications(city);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        void SalvageGate()
        {
            foreach(int s in new[]{-1,1}) B(gold,2*s,0,0,.38f,1.36f,.42f);
            for(int i=-5;i<=5;i++) B(i%2==0?red:snow,.34f*i,.88f,0,.345f,.3f,.21f);
        }

        void Fence(float x,float z,bool vertical)
        {
            B(steel,x,.08f,z,vertical?.15f:1,1.05f,vertical?1:.15f);
            B(dark,x,1.12f,z,vertical?.2f:1,.09f,vertical?1:.2f);
            B(ink,x,.1f,z,.14f,1.2f,.14f);
            B(lemon,x,1.3f,z,.16f,.06f,.16f);
        }

        void SalvageFloor()
        {
            Slab(green,-3,0,36,34,-.1f);
            Slab(0xe3c49d,0,0,30,24,.065f);
            // The approach is part of the continuous freight road.
            Slab(asphalt,0,-15,4,6.1f,.094f);
            for(int i=-15;i<15;i++)
            {
                Fence(i+.5f,12,false);
                if(Mathf.Abs(i+.5f)>2)Fence(i+.5f,-12,false);
                if(i%3==0&&Mathf.Abs(i)>3)Tree(i,-14,.78f);
            }
            for(int i=-12;i<12;i++)
            {
                if(Mathf.Abs(i+.5f)>2) Fence(-15,i+.5f,true);
                Fence(15,i+.5f,true);
                if(i%3==0) Tree(Mathf.Abs(i)<=3 ? 18 : -17,i,.93f);
            }
            foreach(int side in new[]{-1,1})
            {
                for(int i=-9;i<=9;i++) Slab(lemon,i*1.4f,side*4,1,.13f,.08f);
                for(int i=-8;i<=8;i++) Slab(lemon,side*2,i*1.4f,.13f,.94f,.08f);
                for(int i=0;i<3;i++)
                {
                    Slab(lemon,side*.47f,-7-1.35f*i,1.23f,.27f,.09f,-side*35);
                    Slab(lemon,-12-i*1.6f,side*.47f,.27f,1.23f,.145f,side*35);
                }
            }
            for(int i=-1;i<=1;i++)
            {
                Slab(ink,i*7,0,5,5,.097f);
                Slab(0xbda17c,i*7,0,4.55f,4.55f,.11f);
                foreach(int s in new[]{-1,1})
                    for(int n=-3;n<4;n++)
                    {
                        Slab(lemon,i*7+n*.67f,s*2.38f,.35f,.22f,.116f,22);
                        Slab(lemon,i*7+s*2.38f,n*.67f,.22f,.35f,.116f,22);
                    }
            }
        }

        void Wreck(int color,int part)
        {
            if(part==0)
            {
                foreach(int s in new[]{-1,1})foreach(int t in new[]{-1,1})
                {
                    C(ink,s*.79f,.49f,t*1.12f,.41f,.32f,.41f,10,true);
                    C(steel,s*.8f,.49f,t*1.12f,.2f,.35f,.2f,8,true);
                }
            }
            if(part==1)
            {
                B(color,0,.83f,-1.15f,1.65f,.22f,1.12f,0,5);
                B(ink,0,.53f,-1.78f,.92f,.26f,.12f);
                foreach(int s in new[]{-1,1}) B(ivory,s*.64f,.62f,-1.77f,.31f,.17f,.12f);
            }
            if(part==2)
            {
                B(0x38546a,0,.92f,.33f,1.56f,.59f,1.83f);
                B(color,0,1.49f,.33f,1.7f,.14f,1.84f,0,-4);
                foreach(int s in new[]{-1,1}) B(color,.78f*s,.89f,.43f,.1f,.65f,.12f);
                B(ink,-.26f,1.1f,-.61f,.52f,.32f,.05f,0,16);
            }
            if(part==3)
            {
                B(color,0,.42f,0,1.8f,.5f,3.5f);
                B(steel,0,.32f,-1.8f,1.84f,.15f,.2f,0,5);
                B(ink,0,.88f,0,1.55f,.05f,1.88f);
                Block(0,0,1.85f,1,3.5f);
            }
        }

        void Tires()
        {
            for(int i=0;i<4;i++)C(ink,0,.09f+i*.33f,0,.46f,.29f,.46f,12);
            C(dark,0,1.37f,0,.26f,.05f,.26f);
            Block(0,0,.9f,1.35f,.9f);
        }

        void Baler()
        {
            Block(0,0,6,4,4);
            B(dark,0,0,0,6,.4f,4);
            foreach(int s in new[]{-1,1})
            {
                B(gold,s*2.55f,.4f,0,.85f,3,4);
                C(steel,s,3.4f,0,.3f,1.6f,.3f);
                C(ink,s,3.5f,0,.45f,.25f,.45f);
            }
            foreach(int s in new[]{-1,1}) C(steel,s,5.45f,0,.33f,.12f,.29f,8);
            Cap(lemon,0,2.65f,0,6.2f,.95f,4.1f);
            B(gold,0,5,0,3.5f,.45f,1.4f);
            B(steel,0,2.25f,0,4.1f,.37f,3.8f);
            for(int i=-4;i<=4;i++)B(ink,i*.59f,2.79f,-2.06f,.25f,.64f,.06f,0,-28);
            for(int i=0;i<3;i++)
            {
                float x=-3.95f-(i%2)*1.35f;
                B(steel,x,.09f+i/2*1.3f,-1,1.28f,1.28f,1.28f);
                B(wood,x,.09f+i/2*1.3f,-1,.15f,1.31f,1.32f);
            }
            Block(-4.6f,-1,2.6f,2,1.4f);
        }

        void Furnace()
        {
            Block(0,0,6,4,4);
            B(steel,0,0,0,6,3,4);
            RoofFan(-1.65f,3.3f,.62f);
            C(ink,1.85f,7.14f,.75f,.66f,.12f,.68f);
            C(steel,1.85f,7.1f,.75f,.8f,.12f,.8f);
            for(int j=0;j<5;j++) B(ink,0,2.25f+j*.14f,-2.36f,2.44f,.08f,.12f);
            Cap(red,0,3,0,6.2f,.3f,4.25f);
            for(int i=0;i<6;i++)C(i%2==0?ivory:red,1.85f,3.3f+i*.64f,.75f,.62f,.64f,.62f);
            B(ink,0,.1f,-2.1f,3,2.6f,.4f);
            B(0xff5b0a,0,.22f,-2.32f,2.5f,2,.1f);
            B(lemon,0,.25f,-2.4f,2,.94f,.1f);
            foreach(int s in new[]{-1,1}) C(dark,2.4f*s,3.3f,-1,.23f,.81f,.23f);
        }

        void Shed(int color)
        {
            Block(0,0,6,3,5);
            B(color,0,0,0,6,3,5);
            if(color==azure){
                // Arched maintenance hangar, with the yellow entrance frame from the airport.
                for(int i=0;i<12;i++){
                    Vector3 Arch(int j,float z)=>P(3.24f*Mathf.Cos(j*Mathf.PI/12),3+1.91f*Mathf.Sin(j*Mathf.PI/12),z);
                    Face(i%2==0?0x506887:0x597591,Arch(i,-2.7f),Arch(i+1,-2.7f),Arch(i+1,2.7f),Arch(i,2.7f));
                    Face(navy,P(0,3,-2.7f),Arch(i+1,-2.7f),Arch(i,-2.7f));
                    var a=Arch(i,-2.74f);var b=Arch(i+1,-2.74f);
                    Face(gold,a,b,b+Vector3.up*.19f,a+Vector3.up*.19f);
                }
                B(ink,0,.06f,-2.51f,5.7f,2.98f,.15f);
                for(int i=-3;i<=3;i++) B(0x425875,i*.76f,.09f,-2.61f,.72f,2.84f,.12f);
                foreach(int s in new[]{-1,1}) B(gold,s*2.86f,0,-2.64f,.19f,3.1f,.24f);
                B(snow,0,3.49f,-2.83f,1.76f,.17f,.09f);
                B(snow,0,3.19f,-2.83f,.18f,1.08f,.09f);
                B(snow,0,3.22f,-2.83f,.74f,.13f,.09f);
                return;
            }
            BayLights(0,2.94f,-2.65f,1.28f);
            B(ink,0,4.35f,0,.34f,.17f,5.64f);
            foreach(int s in new[]{-1,1}){
                B(gold,s*2.18f,0,-2.57f,.26f,2.72f,.28f);
                B(ivory,s*1.57f,3.52f,-2.76f,3.47f,.16f,.18f,0,-s*20);
                for(int j=0;j<3;j++) B(ink,s*2.18f,.25f+j*.52f,-2.73f,.27f,.17f,.06f);
            }
            for(int i=-2;i<=2;i++) B(blue,i*.72f,1.82f,-2.59f,.62f,.51f,.08f);
            B(ink,0,.1f,-2.51f,4,2.6f,.1f);
            B(ivory,0,2.64f,-2.56f,4.3f,.2f,.21f);
            foreach(int s in new[]{-1,1})
                B(color,s*1.57f,3.54f,0,3.47f,.32f,5.51f,0,-s*20);
            for(int i=-6;i<=6;i++) B(0x73d6e4,i*.46f,4.42f-Mathf.Abs(i)*.167f,0,.1f,.09f,5.48f);
        }

        void Exchange(bool airport)
        {
            Block(0,0,4,3,3);
            int paint=airport?azure:0xc94e27;
            int trim=airport?snow:gold;
            Cap(navy,0,0,0,4.08f,.32f,3.04f);
            B(paint,0,.32f,0,4,2.26f,3);
            B(ink,0,.93f,-1.52f,3.4f,1.48f,.12f);
            Cap(trim,0,.81f,-1.72f,3.65f,.22f,.57f);
            Cap(trim,0,2.56f,0,4.3f,.35f,3.3f);
            Cap(navy,0,2.91f,0,3.91f,.12f,2.95f);
            for(int i=-4;i<=4;i++) B(i%2==0?paint:snow,i*.45f,2.38f,-1.95f,.45f,.25f,.94f);
            foreach(int side in new[]{-1,1}){
                B(trim,side*1.82f,.31f,-1.54f,.18f,2.12f,.18f);
                B(steel,side*1.68f,3.03f,0,.14f,.09f,2.59f);
            }
            if(airport){
                B(snow,0,3.04f,0,.32f,.1f,2.43f);
                foreach(int side in new[]{-1,1}){
                    B(snow,side*.62f,3.04f,.22f,1.24f,.1f,.35f,side*23);
                    B(snow,side*.23f,3.04f,-.91f,.58f,.1f,.2f,side*22);
                }
            } else {
                for(int i=-1;i<=1;i++){
                    float x=i*.64f;
                    Cap(steel,x,3.04f,.11f,.58f,.32f,1.68f);
                    B(snow,x,3.36f,.11f,.37f,.025f,1.44f);
                }
                for(int i=-4;i<=4;i++) Slab(gold,i*.29f,-1.05f,.14f,.4f,3.06f,-32);
            }
        }

        void Recovery()
        {
            Block(0,0,2.55f,2,5);
            B(ink,0,.44f,0,2.4f,.54f,5);
            B(gold,0,.95f,-1.41f,2.45f,1.61f,2.23f);
            B(0x37688d,0,1.44f,-1.44f,2.49f,.84f,2.25f);
            B(lemon,0,2.56f,-1.4f,2.59f,.14f,2.31f);
            B(red,0,2.7f,-1.4f,1.2f,.24f,.4f);
            B(dark,0,1.47f,1,.5f,.44f,3.7f,0,0);
            foreach(int s in new[]{-1,1})foreach(int t in new[]{-1,1})
                C(ink,s*1.09f,.61f,t*1.6f,.55f,.44f,.55f,10,true);
        }

        void AirApron()
        {
            Slab(green,0,0,48,43,-.09f);
            Slab(0xb6c5cf,0,0,34,34,.06f);
            for(int i=-4;i<=4;i++)
            {
                Slab(steel,i*4,0,.045f,34,.066f);
                Slab(steel,0,i*4,34,.045f,.067f);
            }
            Slab(0x495369,-12.8f,0,6,32,.08f);
            for(int i=-6;i<=6;i++)Slab(snow,-12.8f,i*2,.18f,1.1f,.09f);
            for(int s=-1;s<=1;s+=2)
            {
                Slab(snow,-12.8f+s*2.73f,0,.1f,31.7f,.09f);
                Slab(lemon,-1+s*8.3f,0,.16f,22,.09f);
                Slab(lemon,-1,s*11,16.7f,.16f,.09f);
                for(int j=-3;j<=3;j++)Slab(snow,-12.8f+j*.61f,s*14.5f,.35f,2,.1f);
                for(int j=-7;j<=7;j++)C(lemon,-12.8f+s*3,.1f,j*2,.12f,.12f,.12f);
                for(int j=-17;j<17;j++)
                {
                    Fence(17*s,j+.5f,true);
                    if(s<0||Mathf.Abs(j+.5f)>2) Fence(j+.5f,s*17,false);
                    if(j%3==0) Tree(19*s,j,.8f);
                }
                for(int n=0;n<3;n++)Slab(lemon,s*.52f,15.6f-n*1.4f,1.4f,.29f,.1f,-s*35);
            }
        }

        void Tower()
        {
            Block(0,0,4,7,4);
            C(ivory,0,0,0,1.76f,5,1.35f,8);
            C(azure,0,4.62f,0,1.47f,.43f,1.47f,8);
            C(steel,0,5,0,1.48f,.7f,2.4f,8);
            C(0x256495,0,5.7f,0,2.4f,1.6f,2.65f,8);
            for(int i=0;i<8;i++){
                float a=i*Mathf.PI/4;
                B(ink,2.54f*Mathf.Sin(a),5.7f,2.54f*Mathf.Cos(a),.16f,1.6f,.25f,i*45);
            }
            C(ink,0,7.18f,0,2.76f,.13f,2.76f,8);
            C(snow,0,7.3f,0,2.83f,.38f,2.71f,8);
            C(dark,0,7.68f,0,.1f,1.65f,.1f);
            C(red,0,9.3f,0,.2f,.26f,.2f);
            B(ivory,0,8,0,3,.22f,.32f,25);
        }

        void Airliner(int part)
        {
            void Barrel(float z,float end,float startRadius,float endRadius,int paint=0)
            {
                Vector3 RingPoint(int i,float at,float r) => P(r*Mathf.Cos(i*Mathf.PI/8),2+r*Mathf.Sin(i*Mathf.PI/8),at);
                for(int i=0;i<16;i++)
                {
                    var a=RingPoint(i,z,startRadius);var b=RingPoint(i+1,z,startRadius);
                    var d=RingPoint(i,end,endRadius);var e=RingPoint(i+1,end,endRadius);
                    Face(paint!=0?paint:(i>=9&&i<=14?azure:snow),a,b,e,d);
                    Face(steel,P(0,2,z),b,a);
                    Face(steel,P(0,2,end),d,e);
                }
            }
            if(part<2)
            {
                int s=part==0?-1:1;
                // Continuous swept wing with separate flaps and inspection panels.
                Vector3 Edge(float t,float chord) =>
                    P(s*(1+6.8f*t),1.92f+.41f*t,-.38f-2.58f*t+(4-2.74f*t)*chord);
                for(int j=0;j<5;j++){
                    float a=j*.2f,b=a+.2f;
                    void Panel(float back,float front,int color){
                        var p=Edge(a,back);var q=Edge(a,front);
                        var r=Edge(b,front);var t=Edge(b,back);
                        if(s>0) Face(color,p,q,r,t); else Face(color,t,r,q,p);
                    }
                    Panel(-.5f,-.29f,j%2==0?0xa0b1c3:steel);
                    Panel(-.29f,.42f,j==4?azure:snow);
                    Panel(.42f,.5f,steel);
                    var u=Edge(a,.5f);var w=Edge(b,.5f);
                    var down=Vector3.down*.22f;
                    if(s>0) Face(steel,w,u,u+down,w+down); else Face(steel,u,w,w+down,u+down);
                    var l=Edge(a,-.5f);var m=Edge(b,-.5f);
                    if(s>0) Face(steel,l,m,m+down,l+down); else Face(steel,m,l,l+down,m+down);
                    if(s>0) Face(steel,l+down,m+down,w+down,u+down);
                    else Face(steel,l+down,u+down,w+down,m+down);
                }
                B(azure,s*7.8f,2,-2.96f,.24f,1.08f,1.12f);
                B(steel,s*3.94f,1.53f,-.88f,.37f,.61f,1.47f);
                int engine=v.Count;
                C(ink,0,-1.68f,0,.46f,.75f,.68f,12);
                C(azure,0,-.94f,0,.72f,2.23f,.86f,16);
                C(steel,0,.87f,0,.858f,.13f,.864f,16);
                C(snow,0,1.26f,0,.87f,.21f,.85f,16);
                C(ink,0,1.47f,0,.72f,.04f,.72f,16);
                for(int j=0;j<5;j++) B(steel,0,1.51f,0,.1f,.04f,1.33f,j*36);
                C(ivory,0,1.55f,0,.22f,.11f,.12f,8);
                for(int i=engine;i<v.Count;i++)v[i]=P(s*3.94f,1.09f,.3f)+Quaternion.Euler(90,0,0)*v[i];
                Block(s*4.5f,-1.48f,7,2.3f,3.23f);
            }
            else if(part==2)
            {
                Barrel(-9.7f,-5,.31f,1.34f);
                Vector3 Fin(float x,int k)=>k switch {
                    0=>P(x,2.48f,-9.38f),1=>P(x,5.98f,-10.02f),
                    2=>P(x,5.98f,-8.91f),_=>P(x,2.48f,-6.12f)};
                for(int k=0;k<4;k++){
                    int next=(k+1)%4;
                    Face(azure,Fin(-.2f,k),Fin(-.2f,next),Fin(.2f,next),Fin(.2f,k));
                }
                Face(azure,Fin(.2f,0),Fin(.2f,1),Fin(.2f,2),Fin(.2f,3));
                Face(azure,Fin(-.2f,3),Fin(-.2f,2),Fin(-.2f,1),Fin(-.2f,0));
                foreach(int s in new[]{-1,1}){
                    B(snow,s*1.87f,2,-8,4,.23f,1.39f,s*17);
                    B(azure,s*3.54f,2.01f,-8.51f,.62f,.24f,1.42f,s*17);
                    RecycleMark(P(s*.215f,4.21f,-8.73f),Quaternion.Euler(0,-s*90,0),.84f);
                }
                Block(0,-7.3f,1.84f,3,4.6f);
            }
            else if(part==3)
            {
                Barrel(5,7,1.34f,1.18f);
                Barrel(7,8.4f,1.18f,.75f);
                Barrel(8.4f,9,.75f,.21f);
                // Cockpit glass follows the tapered nose, one pane per fuselage facet.
                Vector3 Glass(float angle,float at){
                    float radius=Mathf.Lerp(1.18f,.75f,(at-7)/1.4f)+.018f;
                    return P(radius*Mathf.Cos(angle),2+radius*Mathf.Sin(angle),at);
                }
                for(int j=1;j<7;j++){
                    float a=j*Mathf.PI/8+.018f,b=(j+1)*Mathf.PI/8-.018f;
                    Face(ink,Glass(a,7.04f),Glass(b,7.04f),Glass(b,7.82f),Glass(a,7.82f));
                }
                B(steel,0,.42f,6.1f,.14f,.63f,.17f);
                C(ink,-.19f,.37f,6.1f,.3f,.38f,.3f,10,true);
                Block(0,7,2.4f,3,4);
            }
            else
            {
                float z=part==4?-5:0;
                float opening=z+(part==4?.94f:3.15f);
                Barrel(z,opening,1.34f,1.34f);
                Barrel(opening+1.26f,z+5,1.34f,1.34f);
                Barrel(opening,opening+1.26f,.95f,.95f,ink);
                for(int i=0;i<3;i++) Barrel(opening+i*.58f,opening+i*.58f+.1f,1.35f,1.35f,steel);
                for(int j=-3;j<=3;j++){
                    float a=j*Mathf.PI/8;
                    B(j==2?lemon:ink,1.3f*Mathf.Sin(a),1.96f+1.3f*Mathf.Cos(a),opening+.63f,.085f,.1f,1.31f);
                }
                foreach(int s in new[]{-1,1})
                {
                    for(int i=0;i<7;i++){
                        float at=z+.38f+i*.7f;
                        if(at>opening-.17f && at<opening+1.43f)continue;
                        B(0x234467,s*1.09f,2.51f,at,.065f,.43f,.35f,0,s*34);
                    }
                    B(steel,s*.84f,.45f,z+2,.14f,.76f,.16f);
                    C(ink,s*.84f-.16f,.48f,z+2,.42f,.32f,.42f,10,true);
                    C(steel,s*.84f-.18f,.48f,z+2,.24f,.36f,.24f,10,true);
                }
                Block(0,z+2.5f,2.62f,3,5);
            }
        }
    }
}
