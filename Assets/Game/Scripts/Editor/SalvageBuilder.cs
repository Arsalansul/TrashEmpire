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
            city.salvagePress=Put("Hydraulic baler",-8,8,Baler).transform;
            city.salvageFurnace=Put("Scrap furnace",8,8,Furnace).transform;
            Put("Restoration garage",-9,-8,()=>Shed(teal));
            Put("Metal exchange",11,-9,()=>Exchange(false));
            city.salvageTow=Put("Recovery truck",5,-9,Recovery,true,25).transform;
            MotionPrefabs(city.config);
            for(int j=0;j<3;j++)
                Put("Tire rack",-5+j*.94f,-9,Tires,false,0,"Tires "+j);
            city.wreckParts=new GameObject[12];
            for(int i=0;i<3;i++)
            {
                int color=CarPaint(i);
                for(int j=0;j<4;j++)
                {
                    int part=j;
                    string key=SectionName(i,j);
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
            for(int j=-1;j<=1;j+=2)
                B(0x657080,x+(vertical?0:j*.29f),.1f,z+(vertical?j*.29f:0),vertical?.19f:.065f,1,vertical?.065f:.19f);
            B(dark,x,1.12f,z,vertical?.2f:1,.09f,vertical?1:.2f);
            B(ink,x,.1f,z,.14f,1.2f,.14f);
            B(lemon,x,1.3f,z,.16f,.06f,.16f);
        }

        void SalvageFloor()
        {
            Slab(green,-3,0,36,34,-.1f);
            Slab(0xd4b496,0,0,30,24,.065f);
            foreach(int side in new[]{-1,1}){
                foreach(float z in new[]{-8.5f,8.5f}){
                    Slab(0xb9a496,side*8.5f,z,11,5.9f,.071f);
                    Slab(gold,side*8.5f,z-Mathf.Sign(z)*2.94f,11,.13f,.076f);
                    Slab(gold,side*3,z,.13f,6,.076f);
                }
            }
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
                Slab(0xa9998f,i*7,0,4.55f,4.55f,.11f);
                for(int j=-1;j<=1;j++)
                    Slab(0x96867e,i*7+j*.64f,j*.41f,1.3f,.71f,.113f,32);
                foreach(int s in new[]{-1,1})
                    for(int n=-3;n<4;n++)
                    {
                        Slab(lemon,i*7+n*.67f,s*2.38f,.35f,.22f,.116f,22);
                        Slab(lemon,i*7+s*2.38f,n*.67f,.22f,.35f,.116f,22);
                    }
            }
        }

        [MenuItem("Trash Empire/Refresh scrapyard models")]
        public static void RefreshScrapyard()
        {
            if(Application.isPlaying) return;
            var b=new DistrictBuilder { mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Art/Materials/Daylight.mat") };
            b.Redraw("Salvage court",b.SalvageFloor);
            b.Redraw("Hydraulic baler",b.Baler);
            b.Redraw("Scrap furnace",b.Furnace);
            b.Redraw("Recovery truck",b.Recovery);
            b.Redraw("Restoration garage",()=>b.Shed(teal));
            b.Redraw("Tire rack",b.Tires);
            for(int car=0;car<3;car++)
                for(int part=car==0?0:1;part<4;part++)
                    b.Redraw(SectionName(car,part),()=>b.Wreck(CarPaint(car),part));
            AssetDatabase.SaveAssets();
        }

        static int CarPaint(int car)=>car==0?0xd94835:car==1?azure:0x79ae31;
        static string SectionName(int car,int part)=>part==0?"Salvage wheels":
            "Salvage "+(part==1?"hood":part==2?"cab":"frame")+" "+car;

        // Keep each piece centred on the same chassis pivot for disassembly.
        void Wreck(int color,int part)
        {
            bool hatch=color==azure, dented=color==CarPaint(2);
            const int glass=0x263a50, rust=0x974834;
            if(part==0)
            {
                foreach(int s in new[]{-1,1}) foreach(int t in new[]{-1,1})
                {
                    float x=s*.88f,z=t*1.12f;
                    C(0x202531,x-.16f,.53f,z,.41f,.32f,.41f,12,true);
                    C(steel,x-.18f,.53f,z,.26f,.36f,.26f,10,true);
                    C(ink,x-.19f,.53f,z,.15f,.38f,.15f,8,true);
                }
            }
            if(part==1)
            {
                foreach(int s in new[]{-1,1}){
                    Cap(color,s*.76f,.78f,-1.19f,.32f,.34f,1.23f);
                    B(ink,s*.66f,.59f,-1.82f,.42f,.33f,.13f);
                    B(s<0 && !dented?ivory:rust,s*.66f,.65f,-1.9f,.31f,.18f,.06f);
                }
                B(ink,0,.49f,-1.79f,.91f,.41f,.18f);
                for(int j=0;j<3;j++) B(steel,0,.54f+j*.12f,-1.89f,.78f,.04f,.05f);
                if(hatch){
                    // Missing bonnet exposes the engine and battery.
                    Cap(steel,-.18f,.94f,-1.21f,.62f,.27f,.73f);
                    for(int i=-1;i<=1;i++) B(ink,-.18f,1.21f,-1.21f+i*.19f,.53f,.06f,.08f);
                    B(ink,.37f,.93f,-1.3f,.34f,.25f,.48f);
                    B(red,.37f,1.18f,-1.45f,.18f,.06f,.1f);
                } else {
                    foreach(int s in new[]{-1,1})
                        B(color,s*.32f,.92f,-1.22f,.68f,.21f,1.13f,0,dented?s*19:s*-4);
                    B(rust,-.41f,1.146f,-1.57f,.31f,.035f,.18f,15);
                }
            }
            if(part==2)
            {
                float rear=hatch?1.49f:1.04f, roof=dented?1.55f:1.79f;
                foreach(int s in new[]{-1,1}){
                    float x=s*.83f;
                    B(glass,x,1,.34f,.08f,roof-1,1.83f);
                    B(color,x,1,.24f,.12f,roof-1,.12f);
                    B(color,s*.98f,1.15f,-.43f,.27f,.14f,.21f);
                    B(color,x,1,1.19f,.13f,roof-1,.22f);
                    B(color,x,1,-.54f,.13f,roof-1,.14f);
                }
                Face(glass,P(-.85f,1,-.74f),P(-.78f,roof,-.2f),P(.78f,roof,-.2f),P(.85f,1,-.74f));
                Face(glass,P(.85f,1,1.54f),P(.78f,roof,rear),P(-.78f,roof,rear),P(-.85f,1,1.54f));
                foreach(int s in new[]{-1,1}){
                    float x=s*.79f;
                    Face(color,P(x-.06f,1,-.76f),P(x-.06f,roof,-.22f),P(x+.06f,roof,-.22f),P(x+.06f,1,-.76f));
                }
                Cap(color,0,roof-.065f,(rear-.2f)/2,1.73f,.18f,rear+.26f);
                if(dented){
                    B(ink,-.12f,roof+.12f,.51f,.98f,.03f,.53f,13);
                    B(color,.39f,roof+.15f,.44f,.47f,.08f,.81f,12,-23);
                } else if(!hatch){
                    Face(0x101924,P(-.52f,1.22f,-.61f),P(-.4f,1.68f,-.3f),P(.26f,1.54f,-.4f),P(.4f,1.26f,-.6f));
                    Vector3 Crack(float x,float y)=>P(x,y,-.783f+(y-1)*.684f);
                    Face(steel,Crack(-.36f,1.07f),Crack(-.18f,1.49f),Crack(-.12f,1.44f));
                    Face(steel,Crack(-.18f,1.49f),Crack(.44f,1.62f),Crack(-.12f,1.44f));
                } else foreach(int s in new[]{-1,1}) B(ink,s*.66f,roof+.11f,.66f,.09f,.075f,1.31f);
            }
            if(part==3)
            {
                B(ink,0,.43f,0,1.56f,.34f,3.47f);
                B(color,0,.72f,.44f,1.8f,.31f,2.51f);
                B(steel,0,.35f,-1.8f,1.84f,.15f,.2f,0,5);
                B(ink,0,1.03f,.31f,1.45f,.04f,1.91f);
                B(ink,0,.77f,-1.21f,1.34f,.12f,1.12f);
                foreach(int s in new[]{-1,1}){
                    B(color,s*.85f,.4f,0,.17f,.63f,1.38f);
                    B(steel,s*.945f,.86f,.25f,.04f,.065f,.21f);
                    B(red,s*.63f,.79f,1.71f,.42f,.19f,.1f);
                    B(0x465568,s*.4f,1.07f,.28f,.52f,.19f,.61f);
                    B(steel,s*.49f,.77f,-1.17f,.12f,.14f,1.16f);
                    foreach(int t in new[]{-1,1})
                        C(rust,s*.83f-.1f,.54f,t*1.12f,.23f,.2f,.23f,8,true);
                }
                Block(0,0,1.85f,1,3.5f);
            }
        }

        void Tires()
        {
            for(int i=0;i<4;i++){
                C(0x242937,0,.09f+i*.33f,0,.46f,.29f,.46f,12);
                C(0x3c4554,0,.38f+i*.33f,0,.42f,.05f,.43f,12);
            }
            C(0x121925,0,1.418f,0,.245f,.01f,.245f);
            Block(0,0,.9f,1.35f,.9f);
        }

        [MenuItem("Trash Empire/Install scrapyard motion")]
        public static void InstallScrapyardMotion()
        {
            var current=SceneManager.GetActiveScene();
            if(Application.isPlaying || current.path!=Dir+"Scenes/City.unity" || current.isDirty)
                throw new System.InvalidOperationException("Save and open City first.");
            var b=new DistrictBuilder { scene=current,mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Art/Materials/Daylight.mat") };
            var city=Object.FindFirstObjectByType<CityShift>();
            var root=GameObject.Find("Environment/06 Auto salvage").transform;
            city.salvageTow=root.Find("Recovery truck");
            city.salvagePress=root.Find("Hydraulic baler");
            city.salvageFurnace=root.Find("Scrap furnace");
            city.salvageTow.gameObject.isStatic=false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(city.salvageTow.gameObject);
            b.Redraw("Hydraulic baler",b.Baler);
            b.MotionPrefabs(city.config);
            EditorUtility.SetDirty(city);
            PrefabUtility.RecordPrefabInstancePropertyModifications(city);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(current);
            EditorSceneManager.SaveScene(current);
        }

        void MotionPrefabs(ShiftConfig config)
        {
            GameObject Part(string key,System.Action draw){
                if(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(key))) Redraw(key,draw);
                return Module(key,draw);
            }
            var plan=config.salvage;
            plan.ram=Part("Scrap compactor ram",()=>{
                B(steel,0,2.25f,-.38f,4.1f,.36f,3.65f);
                B(gold,0,2.28f,-2.24f,4.08f,.31f,.14f);
                for(int i=-4;i<=4;i++) B(ink,.44f*i,2.3f,-2.32f,.18f,.26f,.05f,0,-28);
                C(steel,0,2.56f,0,.44f,2.51f,.44f,10);
                C(ink,0,4.52f,0,.54f,.21f,.54f,10);
            });
            plan.spark=Part("Metal spark",()=>B(0xffdb42,0,-.5f,0,1,1,1));
            plan.smoke=Part("Chimney puff",()=>{
                C(0x848797,0,-.48f,0,.22f,.47f,.54f,6);
                C(0xb5b8c2,0,-.01f,0,.54f,.44f,.24f,6);
            });
            EditorUtility.SetDirty(config);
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
            Cap(ink,0,3.6f,0,3.54f,.16f,1.55f);
            C(steel,0,5.45f,0,.37f,.22f,.37f,10);
            Cap(gold,-3.65f,.11f,.8f,1.21f,2.31f,1.65f);
            for(int j=0;j<3;j++) B(ink,-3.66f,1.42f+j*.23f,-.05f,.8f,.1f,.09f);
            for(int j=0;j<2;j++){
                float z=.64f+j*.41f;
                C(ink,-3.67f,2.42f,z,.11f,1.45f,.11f,8);
                B(ink,-2.37f,3.76f,z,2.73f,.23f,.21f);
            }
            B(gold,0,.1f,-2.06f,5.98f,.39f,.22f);
            for(int j=-5;j<=5;j++) B(ink,j*.51f,.13f,-2.19f,.24f,.35f,.08f,0,-28);
            B(gold,0,5,0,3.5f,.45f,1.4f);
            for(int i=-4;i<=4;i++)B(ink,i*.59f,2.79f,-2.06f,.25f,.64f,.06f,0,-28);
            for(int i=0;i<3;i++)
            {
                float x=-3.95f-(i%2)*1.35f;
                B(steel,x,.09f+i/2*1.3f,-1,1.28f,1.28f,1.28f);
                B(wood,x,.09f+i/2*1.3f,-1,.15f,1.31f,1.32f);
                B(wood,x,.09f+i/2*1.3f,-1,1.32f,1.31f,.14f);
                for(int j=-1;j<=1;j++) B(j==0?ink:0xb4c1ce,x+j*.4f,.24f+i/2*1.3f,-1.65f,.22f,.74f,.06f,0,21*j);
            }
            Block(-4.6f,-1,2.6f,2,1.4f);
        }

        void Furnace()
        {
            Block(0,0,6,4,4);
            Cap(0x697383,0,.09f,0,5.92f,2.92f,4);
            Cap(steel,-.4f,3,0,3.42f,1.03f,3.64f);
            foreach(int s in new[]{-1,1}){
                B(0xc94535,-.4f+s*.88f,4.18f,0,1.96f,.21f,3.94f,0,-s*20);
                B(ink,-.4f+s*.82f,3.18f,-1.84f,.66f,.52f,.1f);
                B(ink,1.96f+s*.68f,.09f,-1.75f,.17f,3.32f,.17f);
                B(gold,1.96f+s*.68f,.09f,-1.88f,.13f,3.32f,.14f);
            }
            B(ink,-.4f,3.18f,-1.84f,.66f,.52f,.1f);
            for(int i=0;i<7;i++)
                C(i%2==0?0xbb4935:snow,1.97f,3+i*.55f,.83f,.68f-i*.024f,.55f,.656f-i*.024f,12);
            C(steel,1.97f,6.85f,.83f,.59f,.16f,.59f,12);
            C(ink,1.97f,7.01f,.83f,.44f,.02f,.44f,12);
            B(gold,1.96f,3.3f,-1.27f,1.68f,.16f,1.56f);
            for(int j=0;j<5;j++) B(gold,1.96f,.38f+j*.58f,-1.96f,1.27f,.1f,.1f);
            // Overlapping arched layers keep the hot core readable without point lights.
            void Arch(int paint,float r,float z){
                B(paint,-.4f,.13f,z,2*r,1.25f,.1f);
                Vector3 Arc(int j)=>P(-.4f+r*Mathf.Cos(j*Mathf.PI/8),1.38f+.68f*r*Mathf.Sin(j*Mathf.PI/8),z-.05f);
                for(int j=0;j<8;j++) Face(paint,P(-.4f,1.38f,z-.05f),Arc(j+1),Arc(j));
            }
            Arch(ink,1.72f,-2.05f);
            Arch(0x993320,1.51f,-2.13f);
            Arch(0xff650b,1.27f,-2.21f);
            Arch(0xffba12,.94f,-2.29f);
            for(int j=-3;j<=3;j++){
                float x=-.4f+j*.24f;
                float h=j==0?1.33f:Mathf.Abs(j)==2?1.04f:.7f;
                Face(0xffef7a,P(x-.19f,.18f,-2.38f),P(x+.07f,h,-2.38f),P(x+.18f,.18f,-2.38f));
            }
            B(0xffdf45,-.4f,.13f,-2.4f,1.83f,.22f,.08f);
            Slab(ink,-.4f,-2.67f,3.46f,1.15f,.12f);
            for(int j=-3;j<=3;j++) Slab(gold,-.4f+j*.46f,-3.05f,.21f,.34f,.13f,-29);
            Cap(steel,-3.55f,.11f,-.65f,1.89f,1.62f,2.35f);
            B(ink,-3.55f,1.73f,-.65f,1.64f,.09f,2.13f);
            for(int j=0;j<8;j++) B(j%3==0?0x96563a:steel,-4+j%3*.45f,1.8f+j*.052f,-1.3f+j%4*.42f,.33f,.23f,.9f,j*47,22);
            C(ink,-3.51f,2.04f,.12f,.24f,1.47f,.24f,8);
            B(ink,-2.79f,3.18f,.12f,1.78f,.41f,.43f);
        }

        void Shed(int color)
        {
            Block(0,0,6,3,5);
            B(color,0,0,color==azure?0:-.6f,6,3,color==azure?5:3.8f);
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
            B(ink,0,4.35f,-.64f,.34f,.17f,4.36f);
            foreach(int s in new[]{-1,1}){
                B(gold,s*2.18f,0,-2.57f,.26f,2.72f,.28f);
                B(ivory,s*1.57f,3.52f,-2.76f,3.47f,.16f,.18f,0,-s*20);
                for(int j=0;j<3;j++) B(ink,s*2.18f,.25f+j*.52f,-2.73f,.27f,.17f,.06f);
            }
            for(int i=-2;i<=2;i++) B(0x384957,i*.72f,2.01f,-2.59f,.62f,.36f,.08f);
            B(ink,0,.1f,-2.51f,4,2.6f,.1f);
            Cap(0xbf3823,-2.59f,.1f,-2.69f,.82f,1.06f,.61f);
            for(int i=0;i<3;i++) B(steel,-2.59f,.3f+i*.27f,-3.01f,.55f,.07f,.055f);
            B(navy,0,3.27f,-2.62f,.68f,.26f,.4f);
            B(0xffec93,0,3.22f,-2.81f,.49f,.16f,.18f);
            B(ivory,0,2.64f,-2.56f,4.3f,.2f,.21f);
            foreach(int s in new[]{-1,1})
                B(color,s*1.57f,3.54f,-.64f,3.47f,.32f,4.23f,0,-s*20);
            for(int i=-6;i<=6;i++) B(0x73d6e4,i*.46f,4.42f-Mathf.Abs(i)*.167f,-.64f,.1f,.09f,4.2f);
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
            Cap(ink,0,.44f,0,2.4f,.54f,5);
            Cap(gold,0,.95f,-1.41f,2.45f,1.61f,2.23f);
            B(0x37688d,0,1.44f,-1.44f,2.49f,.84f,2.25f);
            Cap(lemon,0,2.48f,-1.4f,2.59f,.22f,2.31f);
            B(ink,0,2.7f,-1.4f,1.43f,.13f,.49f);
            B(red,0,2.83f,-1.4f,1.22f,.22f,.41f);
            B(ink,0,.91f,-2.55f,1.39f,.45f,.16f);
            for(int j=0;j<3;j++)B(steel,0,.94f+j*.15f,-2.65f,1.24f,.07f,.1f);
            B(steel,0,.54f,-2.58f,2.45f,.26f,.23f);
            foreach(int s in new[]{-1,1}){
                B(snow,s*.94f,.92f,-2.55f,.43f,.34f,.12f);
                B(gold,s*1.17f,1.42f,-2.48f,.2f,.94f,.24f);
                B(ink,s*1.33f,1.71f,-2.19f,.29f,.39f,.21f);
                Cap(gold,s*1.06f,.94f,1.08f,.34f,.44f,2.83f);
                for(int i=0;i<5;i++) B(ink,s*1.24f,1.01f,.12f+i*.49f,.05f,.28f,.22f,30);
                foreach(int t in new[]{-1,1}){
                    C(ink,s*1.09f-.22f,.61f,t*1.6f,.55f,.44f,.55f,12,true);
                    C(steel,s*1.09f-.24f,.61f,t*1.6f,.31f,.48f,.31f,10,true);
                    C(dark,s*1.09f-.27f,.61f,t*1.6f,.15f,.54f,.15f,8,true);
                }
            }
            C(steel,0,.98f,.32f,.73f,.35f,.69f,10);
            B(ink,0,1.31f,.32f,.92f,.67f,.83f);
            B(0x485568,0,2.18f,1.63f,3.32f,.42f,.52f,-90,28);
            C(gold,-.34f,3.16f,3.06f,.24f,.68f,.24f,10,true);
            C(ink,0,1.94f,3.06f,.055f,1.22f,.055f,6);
            B(steel,0,1.68f,3.06f,.33f,.31f,.24f);
            B(ink,0,1.36f,3.06f,.1f,.32f,.1f);
            B(ink,.12f,1.31f,3.06f,.34f,.11f,.13f);
            B(ink,.25f,1.42f,3.06f,.1f,.15f,.12f);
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
