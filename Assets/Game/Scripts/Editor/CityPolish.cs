using UnityEditor;
using UnityEngine;

namespace TrashEmpire
{
    public partial class DistrictBuilder
    {
        [MenuItem("Trash Empire/Refresh repair hammer")]
        public static void RefreshRepairHammer()
        {
            var b = new DistrictBuilder { mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Art/Materials/Daylight.mat") };
            const string key="Repair hammer";
            var config=AssetDatabase.LoadAssetAtPath<ShiftConfig>(Dir+"Configs/Shift.asset");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(key))) b.Redraw(key,b.Hammer);
            config.motion.repairHammer=b.Module(key,b.Hammer);
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssetIfDirty(config);
        }

        // Local origin is the right shoulder. The grip crosses the closed hand.
        void Hammer()
        {
            B(0x27324b,0,-.56f,.07f,.105f,.25f,.105f);
            B(0xffad19,0,-.87f,.07f,.085f,.32f,.085f);
            B(0x33445e,0,-.96f,.07f,.22f,.21f,.39f);
            foreach (int side in new[]{-1,1})
                B(0xc5d9ee,0,-.95f,.07f+side*.21f,.2f,.19f,.06f);
            B(0xffbd25,0,-.97f,.07f,.23f,.23f,.09f);
        }

        [MenuItem("Trash Empire/Refresh residential buildings")]
        static void RefreshHomes()
        {
            if (Application.isPlaying) return;
            var b = new DistrictBuilder { mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Art/Materials/Daylight.mat") };
            b.Redraw("North cottages",b.NorthCottages);
            b.Redraw("East villas",()=>b.Villas(1));
            b.Redraw("West villas",()=>b.Villas(-1));
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Trash Empire/Refresh trees and press")]
        static void UpdateDistricts()
        {
            if (Application.isPlaying) return;
            RefreshHomes();
            var b = new DistrictBuilder { mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Art/Materials/Daylight.mat") };
            b.Redraw("Street furniture",b.StreetFurniture);
            b.Redraw("Orchard 00",()=>b.DrawOrchard(0));
            b.Redraw("Orchard 10",()=>b.DrawOrchard(1));
            b.Redraw("Twin press",b.Press);
            b.InstallRam();
            AssetDatabase.SaveAssets();
        }

        public static void RefreshTruckAndLink()
        {
            if(Application.isPlaying) return;
            var b=new DistrictBuilder { mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Art/Materials/Daylight.mat") };
            b.Redraw("Canal",b.CanalGround);
            b.Redraw("Salvage court",b.SalvageFloor);
            b.RefreshTruck();
            AssetDatabase.SaveAssets();
        }

        void RefreshTruck()
        {
            RebuildCounter("Truck",()=>{
                Truck();
                for(int i=0;i<v.Count;i++) v[i]-=P(8,0,-10);
            });
        }

        [MenuItem("Trash Empire/Refresh commercial and industrial buildings")]
        static void RefreshBuildings()
        {
            if (Application.isPlaying) return;
            var b = new DistrictBuilder { mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Art/Materials/Daylight.mat") };
            var c = AssetDatabase.LoadAssetAtPath<ShiftConfig>(Dir+"Configs/Shift.asset");
            b.RefreshTruck();
            string[] sections={"port wing","starboard wing","tail","nose","aft cabin","forward cabin"};
            for(int i=0;i<sections.Length;i++)
                b.Redraw("Airliner "+sections[i],()=>b.Airliner(i));
            b.Redraw("Plant shell",b.PlantShell);
            b.Redraw("Supermarket facade",b.SupermarketFacade);
            b.Redraw("Corner services",b.CornerServices);
            b.Redraw("Playground sales",b.PlaygroundKiosk);
            b.Redraw("Market recycling",b.MarketKiosk);
            b.Redraw("Dispatch garage",b.Garage);
            b.Redraw("Glass sorter",()=>b.Station(c.factory,false));
            b.Redraw("Crate molder",()=>b.Station(c.factory,true));
            b.Redraw("Loader cart",b.Cart);
            b.Redraw("Twin press",b.Press);
            b.Redraw("Restoration garage",()=>b.Shed(teal));
            b.Redraw("Maintenance hangar",()=>b.Shed(azure));
            b.Redraw("Hydraulic baler",b.Baler);
            b.Redraw("Scrap furnace",b.Furnace);
            b.Redraw("Metal exchange",()=>b.Exchange(false));
            b.Redraw("Air freight",()=>b.Exchange(true));
            b.Redraw("Air traffic control",b.Tower);
            AssetDatabase.SaveAssets();
        }

        // Shared chamfered cap. No separate renderers or materials.
        void Cap(int paint,float x,float y,float z,float w,float h,float d)
        {
            float bevel=Mathf.Min(h*.42f,.13f);
            B(paint,x,y,z,w,h-bevel,d);
            Vector3 Rim(int i,float t)=>P(x+(i<2?-1:1)*(w*.5f-t),y+h-bevel+t,
                z+(i==1 || i==2?1:-1)*(d*.5f-t));
            for(int i=0;i<4;i++){
                int j=(i+1)%4;
                Face(paint,Rim(i,0),Rim(j,0),Rim(j,bevel),Rim(i,bevel));
            }
            Face(paint,Rim(0,bevel),Rim(1,bevel),Rim(2,bevel),Rim(3,bevel));
        }

        // Three arrows on a local XY plane, facing the street or the overhead camera.
        void RecycleMark(Vector3 origin,Quaternion orientation,float size)
        {
            for(int i=0;i<3;i++){
                var rot=orientation*Quaternion.Euler(0,0,-120*i);
                Vector3 At(float x,float y)=>origin+rot*P(x*size,y*size,0);
                Face(snow,At(-.66f,-.10f),At(-.34f,.46f),At(-.13f,.34f),At(-.45f,-.22f));
                Face(snow,At(-.49f,.54f),At(-.04f,.75f),At(.02f,.25f));
            }
        }

        void RoofFan(float x,float y,float z)
        {
            B(ink,x,y,z,1.7f,.09f,1.7f);
            Cap(steel,x,y+.09f,z,1.54f,.39f,1.54f);
            C(ink,x,y+.48f,z,.62f,.07f,.62f,12);
            for(int i=0;i<3;i++) B(steel,x,y+.55f,z,.18f,.04f,1.08f,i*60);
            C(ivory,x,y+.59f,z,.16f,.07f,.13f,8);
        }

        void BayLights(float x,float y,float z,float spacing)
        {
            foreach(int s in new[]{-1,1}){
                B(ink,x+s*spacing,y,z,.54f,.32f,.32f);
                B(0xffe891,x+s*spacing,y+.04f,z-.16f,.4f,.19f,.14f);
            }
        }

        void Redraw(string label,System.Action draw)
        {
            group = new GameObject(label);
            try
            {
                draw();
                var source = group.GetComponents<BoxCollider>();
                using var edit = new PrefabUtility.EditPrefabContentsScope(PrefabPath(label));
                var target = edit.prefabContentsRoot.GetComponents<BoxCollider>();
                if (source.Length!=target.Length)
                    throw new System.InvalidOperationException(label+" collider layout changed");
                for (int i=0;i<source.Length;i++)
                {
                    target[i].center = source[i].center;
                    target[i].size = source[i].size;
                }
                SaveMesh(label);
            }
            finally { Object.DestroyImmediate(group); }
        }

        void InstallRam()
        {
            var plate = Module("Hydraulic ram",()=>
            {
                B(dark,0,0,-.24f,1.92f,.4f,1.53f);
                B(navy,0,.4f,-.22f,1.66f,.12f,1.16f);
                C(0xd2e3f2,0,.52f,0,.22f,1.45f,.22f,12);
                for (int i=-2;i<=2;i++) B(gold,i*.36f,.02f,-1.017f,.19f,.37f,.038f,0,-28);
            });
            using var edit = new PrefabUtility.EditPrefabContentsScope(PrefabPath("Twin press"));
            var root = edit.prefabContentsRoot;
            if (root.GetComponent<HydraulicPress>()) return;
            var press = root.AddComponent<HydraulicPress>();
            Transform Child(GameObject prefab,bool active)
            {
                var child = (GameObject)PrefabUtility.InstantiatePrefab(prefab,root.transform);
                child.SetActive(active);
                PrefabUtility.RecordPrefabInstancePropertyModifications(child);
                return child.transform;
            }
            press.ram = Child(plate,true);
            press.ram.localPosition = Vector3.up*press.top;
            PrefabUtility.RecordPrefabInstancePropertyModifications(press.ram);
            press.paper = Child(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath("Paper bale")),false);
            press.plastic = Child(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath("Plastic block")),false);
        }
    }
}
