using UnityEditor;
using UnityEngine;

namespace TrashEmpire
{
    public partial class DistrictBuilder
    {
        [MenuItem("Trash Empire/Create playground")]
        static void CreatePlayground()
        {
            const string path = Dir + "Configs/Playground.asset";
            if (AssetDatabase.LoadAssetAtPath<PlaygroundPlan>(path)) return;
            var builder = new DistrictBuilder { mat = AssetDatabase.LoadAssetAtPath<Material>(Dir+"Art/Materials/Daylight.mat") };
            builder.InstallYard(path);
        }

        void InstallYard(string path)
        {
            var p = ScriptableObject.CreateInstance<PlaygroundPlan>();
            LitterLayout.Playground(p);
            p.truckRoute = new[]{ P(-12.55f,0,-11.65f),P(-10.9f,0,-11.5f),P(-10.9f,0,-2.3f),
                P(-26.4f,0,-2.3f),p.origin+p.intake };
            p.cardboard = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath("Cardboard")).transform;
            p.bin = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath("Supply bin")).transform;
            p.ground = Module("Playground paths",()=>YardGround(p)).transform;
            p.ride = Module("Carousel",Carousel).transform;
            p.seat = Module("Carousel seat",Seat).transform;
            p.swing = Module("Swings",Swings).transform;
            p.slide = Module("Slide",Slide).transform;
            p.entrance = Module("Playground barrier",EntryBarrier).transform;
            p.gate = Module("West gate",()=>Fence(0,0,8,true)).transform;
            p.pressView = Module("Twin press",Press).transform;
            p.loader = Module("Loader cart",Cart).transform;
            p.block = Module("Plastic block",PlasticBlock).transform;
            p.bale = Module("Paper bale",()=>Bundle(0xcf8749)).transform;
            p.kiosk = Module("Playground sales",PlaygroundKiosk).transform;
            AssetDatabase.CreateAsset(p,path);
            var config=AssetDatabase.LoadAssetAtPath<ShiftConfig>(Dir+"Configs/Shift.asset");
            config.playground=p;
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Trash Empire/Create playground barrier")]
        static void InstallBarrier()
        {
            var p = AssetDatabase.LoadAssetAtPath<PlaygroundPlan>(Dir+"Configs/Playground.asset");
            var builder = new DistrictBuilder { mat = AssetDatabase.LoadAssetAtPath<Material>(Dir+"Art/Materials/Daylight.mat") };
            p.entrance = builder.Module("Playground barrier",builder.EntryBarrier).transform;
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssetIfDirty(p);
        }

        void EntryBarrier()
        {
            const int warning = 0xf03f32;
            var posts = group;
            group = new GameObject("Arm");
            group.transform.SetParent(posts.transform,false);
            group.transform.localPosition = P(0,1.15f,-1.65f);
            for (int i=0;i<9;i++)
                B(i%2==0 ? warning : ivory,0,-.13f,(i+.5f)*3.3f/9,.24f,.26f,3.3f/9);
            SaveMesh("Playground barrier arm");
            group = posts;
            foreach (int side in new[]{-1,1})
            {
                float z=side*1.65f;
                B(dark,0,.09f,z,.58f,.19f,.56f);
                B(gold,0,.28f,z,.41f,.75f,.4f);
                B(dark,0,.68f,z,.43f,.18f,.42f);
                B(dark,0,1,z,.48f,.13f,.46f);
                if (side<0) C(gold,-.29f,1.15f,z,.17f,.58f,.17f,12,true);
            }
        }

        void YardGround(PlaygroundPlan p)
        {
            Slab(lawn,0,0,30,24,.05f);
            Slab(0x62bdeb,0,0,22,16,.08f);
            Slab(0xffce4c,-5.5f,-4,11,8,.09f);
            Slab(0xff808e,5.5f,-4,11,8,.09f);
            Slab(paving,2.3f,0,26.4f,3.3f,.105f);
            Slab(paving,-1,0,3,16,.11f);
            C(paving,-1,.1f,0,4.6f,.02f,4.6f,36);
            foreach(int s in new[]{-1,1})
            {
                if (s>0) Fence(0,s*7.97f,58);
                else
                {
                    Fence(-4.5f,-7.97f,34);
                    Fence(8.17f,-7.97f,15);
                    Slab(paving,3.65f,-8.5f,3.3f,4,.112f);
                    for (int i=0;i<5;i++) Slab(ivory,3.65f,-7.8f-i*.53f,2.6f,.29f,.123f);
                }
                foreach(int t in new[]{-1,1})
                {
                    if (s<0) Fence(-10.96f,t*3.99f,21,true);
                    else Fence(10.96f,t*4.77f,17,true);
                    Tree(s*12,t*6.3f);
                    Tree(s*7,t*9.6f);
                    if (s<0 || t>0) Flowers(s*3,t*8.9f);
                }
            }
            void Pad(Vector3 at,int color)
            {
                C(ivory,at.x,.12f,at.z,1,.03f,1,12);
                C(color,at.x,.15f,at.z,.88f,.03f,.88f,12);
                foreach(int s in new[]{-1,1}) Slab(ivory,at.x,at.z+s*.17f,.51f,.14f,.2f,s*42);
            }
            Pad(p.intake,teal); Pad(p.output,gold); Pad(p.sale,green); Pad(p.repair,red);
        }

        void Carousel()
        {
            C(gold,0,.12f,0,2.63f,.29f,2.63f,32);
            C(red,0,.41f,0,2.51f,.09f,2.51f,32);
            C(gold,0,.5f,0,.35f,2.55f,.35f);
            C(gold,0,2.94f,0,2.63f,.18f,2.63f,20);
            Vector3 Rim(int i)=>Quaternion.Euler(0,i*18,0)*P(0,3.12f,2.64f);
            for(int i=0;i<20;i++)
            {
                Face(i%2==0?red:ivory,Rim(i),Rim(i+1),P(0,4.22f,0));
                var edge=Rim(i);
                Bush(edge.x,2.75f,edge.z,.24f,gold);
            }
            Bush(0,4.08f,0,.36f,gold);
            Block(0,0,4.5f,3,4.5f);
        }

        void Seat()
        {
            C(gold,0,.5f,0,.06f,2.5f,.06f);
            B(teal,0,.78f,0,.83f,.22f,.72f);
            B(teal,0,1,-.32f,.84f,.47f,.14f);
            foreach(int s in new[]{-1,1}) B(0x27d7bc,s*.38f,1,0,.12f,.31f,.68f);
        }

        void Swings()
        {
            B(gold,0,2.96f,0,4,.23f,.25f);
            foreach(int s in new[]{-1,1})
            {
                B(red,s*1.8f,.1f,0,.23f,2.91f,.25f);
                B(teal,s*.87f,.65f,0,1.07f,.17f,.6f);
                foreach(int t in new[]{-1,1}) B(ivory,s*.87f+t*.43f,.8f,0,.06f,2.18f,.06f);
            }
            Block(0,0,3.95f,3,.8f);
        }

        void Slide()
        {
            for(int i=0;i<6;i++) B(teal,-1.3f,.13f+i*.36f,-1.6f+i*.34f,1.24f,.24f,.38f);
            B(gold,-1.3f,2,.71f,1.5f,.16f,1.65f);
            C(red,-1.3f,3.45f,.7f,1.52f,.83f,0,4);
            foreach(int s in new[]{-1,1})
            {
                B(gold,-1.3f+s*.63f,.12f,1.14f,.19f,3.52f,.19f);
                B(gold,.65f,1.04f,.57f+s*.54f,3.16f,.38f,.14f,0,-36);
            }
            B(0xffce37,.65f,1,.57f,3.16f,.15f,1.06f,0,-36);
            Block(0,0,4,3,3);
        }

        void Press()
        {
            B(teal,0,.11f,0,3,.34f,2);
            B(navy,0,.45f,-.3f,2,.04f,1.45f);
            B(teal,0,.44f,.68f,2.4f,1.6f,.3f);
            foreach(int side in new[]{-1,1})
            {
                float x=side*1.21f;
                B(navy,x,.1f,-.31f,.56f,.4f,1.65f);
                B(gold,x,.5f,-.13f,.45f,2.85f,1.15f);
                B(0xffdd46,x,3.35f,-.13f,.46f,.12f,1.16f);
                B(dark,x*1.18f,1,.32f,.38f,1.2f,.8f);
                B(ivory,x,2.96f,-.74f,.19f,.19f,.1f);
            }
            for(int i=-2;i<=2;i++) B(navy,i*.4f,2.96f,-.35f,.17f,.23f,.06f,0,-28);
            C(steel,0,4.04f,0,.32f,.12f,.29f,8);
            Cap(gold,0,2.91f,0,2.32f,.34f,.67f);
            C(blue,0,2.63f,0,.43f,1.35f,.43f,12);
            C(navy,0,2.58f,0,.51f,.15f,.51f,12);
            C(navy,0,3.95f,0,.45f,.09f,.45f,12);
            B(dark,1.21f,1.19f,-.81f,.52f,1.31f,.31f);
            B(ivory,1.21f,1.94f,-1,.45f,.46f,.11f);
            B(navy,1.21f,2.04f,-1.09f,.06f,.28f,.04f,0,-39);
            B(green,1.21f,1.61f,-1,.24f,.21f,.14f);
            B(red,1.21f,1.29f,-1,.24f,.21f,.14f);
            B(teal,1.91f,.21f,.23f,.95f,.21f,1.05f);
            for (int i=0;i<4;i++) B(0xa0b3ba,1.57f+i*.23f,.42f,.23f,.17f,.11f,.89f);
            Block(0,0,3,3,2);
        }

        [UnityEditor.MenuItem("Trash Empire/Refresh plastic block")]
        public static void RefreshPlasticBlock()
        {
            var b = new DistrictBuilder { mat=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(Dir+"Art/Materials/Daylight.mat") };
            b.Redraw("Plastic block",b.PlasticBlock);
            UnityEditor.AssetDatabase.SaveAssets();
        }

        void PlasticBlock()
        {
            B(0xe33236,0,0,0,.46f,.27f,.46f);
            B(0xff5445,0,.27f,0,.46f,.04f,.46f);
        }

        void Bundle(int color)
        {
            B(color,0,0,0,.76f,.29f,.57f);
            foreach(int s in new[]{-1,1}) B(ivory,s*.21f,0,0,.09f,.31f,.59f);
        }

        void Cart()
        {
            B(navy,0,.29f,0,1.13f,.37f,1.78f);
            B(gold,0,.63f,0,1.16f,.27f,1.76f);
            B(teal,0,.9f,-.48f,.96f,.62f,.52f);
            B(0xffbd87,0,1.52f,-.48f,.52f,.48f,.5f);
            C(gold,0,1.94f,-.48f,.44f,.22f,.32f);
            foreach(int s in new[]{-1,1})
            {
                foreach(int t in new[]{-1,1}){
                    C(dark,s*.57f-.11f,.39f,t*.56f,.33f,.22f,.33f,10,true);
                    C(steel,s*.57f-.13f,.39f,t*.56f,.17f,.26f,.17f,10,true);
                    B(ink,s*.48f,.87f,-.49f+t*.38f,.09f,1.48f,.1f);
                }
                B(ink,s*.48f,.62f,.08f,.12f,1.53f,.14f);
                B(steel,s*.33f,.81f,.72f,.14f,.12f,1.28f);
                B(ink,s*.12f,1.77f,-.224f,.06f,.08f,.04f);
            }
            Cap(gold,0,.62f,-.9f,1.14f,.5f,.41f);
            for(int j=-1;j<=1;j++) B(ink,0,2.32f,-.48f+j*.38f,1.12f,.1f,.13f);
            B(gold,0,1.99f,.08f,1.16f,.13f,.18f);
        }
    }
}
