using UnityEditor;
using UnityEngine;
using System.Linq;

namespace TrashEmpire
{
    public partial class DistrictBuilder
    {
        [MenuItem("Trash Empire/Create park")]
        static void CreatePark()
        {
            const string path = Dir + "Configs/Park.asset";
            if (AssetDatabase.LoadAssetAtPath<ParkPlan>(path)) return;
            var b = new DistrictBuilder { mat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "Art/Materials/Daylight.mat") };
            b.InstallPark(path);
        }

        void InstallPark(string path)
        {
            var plan = ScriptableObject.CreateInstance<ParkPlan>();
            plan.paths = Clusters(new(-3.4f,-2.7f),new(-6.8f,0),new(-3.5f,2.48f));
            plan.terrace = Clusters(new(3.55f,-2.65f),new(5.6f,-1.55f),new(3.5f,.3f));
            plan.bin = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath("Supply bin")).transform;
            plan.glass = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath("Glass")).transform;
            plan.visitors = Module("Cafe guests", Guests).transform;
            plan.water = Module("Fountain jets", Jets).transform;
            plan.awning = Module("Cafe canopy", Canopy).transform;
            plan.vacuum = Module("Vacuum", Vacuum).transform;
            var bench = Module("Park bench", Bench);
            var cafe = Module("Park cafe", Cafe);
            var umbrella = Module("Parasol table", Parasol);
            var fountain = Module("Park fountain", Fountain);
            var tree = Module("Park oak", () => Tree(0,0,.72f));
            using (var edit = new PrefabUtility.EditPrefabContentsScope(PrefabPath("Garden")))
            {
                group = edit.prefabContentsRoot;
                foreach (var box in group.GetComponents<BoxCollider>()) Object.DestroyImmediate(box);
                Object.DestroyImmediate(group.GetComponent<MeshRenderer>());
                Object.DestroyImmediate(group.GetComponent<MeshFilter>());
                ParkLoop();
                SaveMesh("Garden");
                void PlacePart(GameObject asset, float x, float z, float angle = 0)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, group.transform);
                    go.transform.localPosition = P(x,0,z);
                    go.transform.localRotation = Quaternion.Euler(0,angle,0);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
                }
                PlacePart(cafe,6.4f,2.96f);
                PlacePart(fountain,0,0);
                foreach (int s in new[]{-1,1})
                {
                    PlacePart(tree,-7.68f,s*3.28f);
                    PlacePart(bench,-4.4f,s*1.22f,s>0?0:180);
                    PlacePart(umbrella,7.32f,-1.16f+s*1.34f);
                }
            }
            AssetDatabase.CreateAsset(plan,path);
            var config = AssetDatabase.LoadAssetAtPath<ShiftConfig>(Dir+"Configs/Shift.asset");
            config.park = plan;
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        static Vector2[] Clusters(params Vector2[] centers) => centers.SelectMany(center =>
            Enumerable.Range(0,10).Select(i => center + new Vector2((i%5-2)*.42f,(i/5-.5f)*.52f))).ToArray();

        void ParkLoop()
        {
            Slab(lawn,0,0,17.4f,8.6f,.088f);
            Slab(paving,0,0,2.1f,8.6f,.1f);
            C(paving,0,.09f,0,3,.02f,3,32);
            Slab(paving,4.99f,-.6f,6.2f,6.1f,.103f);
            Slab(paving,-6.72f,0,1.95f,4.9f,.101f);
            foreach (int s in new[]{-1,1})
            {
                Slab(paving,-3.82f,s*2.64f,4.64f,1.86f,.102f);
                for(int i=0;i<=9;i++)
                {
                    float a=i*Mathf.PI/18;
                    C(paving,-5.47f-1.24f*Mathf.Cos(a),.089f,1.37f*s+s*1.24f*Mathf.Sin(a),.99f,.017f,.99f,16);
                }
                Fence(5*s,-4.21f,18); Fence(5*s,4.21f,18);
                Fence(8.49f*s,0,22,true);
                Lamp(1.96f*s,-3.83f);
                Bush(-7.92f,.1f,s*1.93f,.44f,leaf);
            }
        }

        void Bench()
        {
            for(int i=-1;i<=1;i++) B(wood,0,.48f,i*.22f,1.88f,.12f,.19f);
            B(wood,0,.8f,.34f,1.88f,.37f,.12f);
            foreach(int s in new[]{-1,1}) B(dark,s*.67f,.1f,0,.12f,.85f,.62f);
            Block(0,0,1.88f,1,.76f);
        }

        void Fountain()
        {
            C(ivory,0,.11f,0,1.28f,.53f,1.28f,16);
            C(0xa78e79,0,.64f,0,1.12f,.02f,1.12f,16);
            C(paving,0,.66f,0,.38f,.75f,.22f);
            C(ivory,0,1.4f,0,.26f,.34f,.78f,12);
            C(gold,0,1.74f,0,.15f,.4f,.08f);
            Block(0,0,2.38f,2,2.38f);
            C(gold,0,.12f,-2.15f,.5f,.04f,.5f,12);
            C(ivory,0,.16f,-2.15f,.31f,.04f,.31f,12);
            C(blue,0,.2f,-2.15f,.21f,.04f,.21f);
        }

        void Jets()
        {
            C(0x22cadd,0,.66f,0,1.14f,.08f,1.14f,16);
            C(blue,0,1.74f,0,.74f,.09f,.74f,12);
            C(0x81edff,0,1.83f,0,.14f,.86f,.06f);
            for(int i=0;i<6;i++)
            {
                var p=Quaternion.Euler(0,i*60,0)*Vector3.forward*.79f;
                C(0x71eaff,p.x,.73f,p.z,.1f,1.08f,.067f,6);
                Bush(p.x,.72f,p.z,.14f,ivory);
            }
        }

        void Cafe()
        {
            B(0xff996b,0,.1f,0,3.28f,2.27f,1.8f);
            B(ivory,0,2.37f,0,3.48f,.22f,2);
            B(red,0,2.59f,0,3.12f,.09f,1.7f);
            B(dark,0,.95f,-.92f,2.84f,1.11f,.1f);
            B(wood,0,.86f,-1,3,.15f,.5f);
            for(int j=-2;j<=2;j++) C(j%2==0?ivory:teal,j*.48f,1,-1,.1f,.32f,.13f);
            Block(0,0,3.28f,2.6f,2);
        }

        void Canopy()
        {
            for(int i=-4;i<=4;i++)
            {
                int color=i%2==0?red:ivory;
                B(color,6.4f+i*.38f,2.12f,1.72f,.38f,.17f,1);
                B(color,6.4f+i*.38f,1.94f,1.27f,.38f,.2f,.12f);
            }
        }

        void Parasol()
        {
            C(wood,0,.1f,0,.08f,1.97f,.08f);
            C(ivory,0,.73f,0,.51f,.1f,.51f);
            C(gold,0,1.95f,0,.92f,.41f,.1f,8);
            foreach(int s in new[]{-1,1})
            {
                C(wood,s*.73f,.1f,0,.13f,.35f,.15f);
                C(ivory,s*.73f,.45f,0,.22f,.09f,.22f);
            }
            Block(0,0,1.72f,1,.92f);
        }

        void Guests()
        {
            for(int i=0;i<3;i++)
            {
                float x=3.15f+i*1.19f,z=i==0?2.63f:-3.38f;
                foreach(int s in new[]{-1,1}) B(navy,x+s*.14f,.11f,z,.21f,.54f,.26f);
                B(i==0?red:i==1?gold:teal,x,.61f,z,.61f,.55f,.38f);
                B(0xffbb85,x,1.16f,z,.52f,.5f,.48f);
                B(i==1?wood:dark,x,1.55f,z,.57f,.22f,.54f);
                foreach(int s in new[]{-1,1}) B(dark,x+s*.11f,1.35f,z-.25f,.06f,.08f,.04f);
            }
        }

        void Vacuum()
        {
            B(navy,.54f,.57f,.56f,.15f,.18f,1.2f);
            B(gold,.54f,.44f,1.15f,.64f,.24f,.4f);
            B(dark,.54f,.43f,1.35f,.51f,.13f,.06f);
            B(teal,.54f,.54f,.09f,.33f,.42f,.52f);
        }
    }
}
