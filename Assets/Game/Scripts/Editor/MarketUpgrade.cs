using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TrashEmpire
{
    public partial class DistrictBuilder
    {
        [MenuItem("Trash Empire/Install market")]
        static void InstallMarket()
        {
            var current = SceneManager.GetActiveScene();
            if (current.isDirty || Application.isPlaying || current.path != Dir + "Scenes/City.unity")
                throw new System.InvalidOperationException("Open saved City scene");
            var city = Object.FindFirstObjectByType<CityShift>();
            if (city.marketSale) return;
            var builder = new DistrictBuilder { shift = city, scene = current,
                mat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "Art/Materials/Daylight.mat") };
            builder.AddMarket();
            EditorUtility.SetDirty(city.config);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(current);
            EditorSceneManager.SaveScene(current);
        }

        [MenuItem("Trash Empire/Refresh market props")]
        static void RefreshMarketProps()
        {
            var current = SceneManager.GetActiveScene();
            if (current.isDirty || Application.isPlaying || current.path != Dir + "Scenes/City.unity")
                throw new System.InvalidOperationException("Open saved City scene");
            var van = GameObject.Find("Vehicles/Delivery van").transform;
            var builder = new DistrictBuilder { group = new GameObject("Shopping carts"),
                mat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "Art/Materials/Daylight.mat") };
            try
            {
                builder.DrawMarketProps();
                builder.SaveMesh("Shopping carts");
            }
            finally { Object.DestroyImmediate(builder.group); }
            van.position = new Vector3(10,0,46);
            PrefabUtility.RecordPrefabInstancePropertyModifications(van);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(current);
            EditorSceneManager.SaveScene(current);
        }

        void AddMarket()
        {
            Transform FindRoot(string label) => System.Array.Find(scene.GetRootGameObjects(), go => go.name == label).transform;
            var square = FindRoot("Environment").Find("02 Market square");
            var pickups = FindRoot("Gameplay").Find("Pickups");
            var parent = pickups.Find("Cardboard");
            if (!parent)
            {
                parent = new GameObject("Cardboard").transform;
                parent.SetParent(pickups,false);
            }

            var box = Module("Market parcel", () =>
            {
                B(0xd58a45,0,0,0,.9f,.65f,.76f);
                B(0xffbd6d,0,.58f,0,.91f,.08f,.77f);
                B(0xffdf99,0,.42f,0,.16f,.25f,.78f);
                B(ivory,.24f,.17f,-.382f,.23f,.15f,.015f);
            });
            const string path = Dir + "Prefabs/Pickups/Market stack.prefab";
            var stack = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!stack)
            {
                var temp = new GameObject("Market stack");
                var collider = temp.AddComponent<BoxCollider>();
                collider.size = P(4.68f,2.68f,3.2f);
                collider.center = Vector3.up * 1.34f;
                // 20 + 12 + 6 + 2. Children are removed in reverse order.
                for (int layer=0;layer<4;layer++)
                for (int z=0;z<4-layer;z++)
                for (int x=0;x<5-layer;x++)
                {
                    var parcel = (GameObject)PrefabUtility.InstantiatePrefab(box,temp.transform);
                    parcel.transform.localPosition = P((x-2+layer*.5f)*.94f,layer*.67f,(z-1.5f+layer*.5f)*.8f);
                }
                stack = PrefabUtility.SaveAsPrefabAsset(temp,path);
                Object.DestroyImmediate(temp);
            }
            var road = Module("Freight access", FreightAccess);
            var kiosk = Module("Market recycling", MarketKiosk);
            Transform Place(GameObject prefab, Transform holder, float x, float z, bool scenery)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab,holder);
                go.transform.position = square.position + P(x,.12f,z);
                go.isStatic = scenery;
                PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(go);
                return go.transform;
            }
            foreach (var old in parent.GetComponentsInChildren<Transform>(true))
                if (old.parent == parent && old.name == "Cardboard" && old.position.z > 27)
                    Object.DestroyImmediate(old.gameObject);
            Place(road,square,0,0,true);
            shift.marketSale = Place(kiosk,square,-9.6f,-9,true);
            shift.marketPiles = new BoxCollider[3];
            for (int i=0;i<3;i++)
                shift.marketPiles[i] = Place(stack,parent,(i-1)*5.25f,-9,false).GetComponent<BoxCollider>();
            LitterLayout.Market(shift);
            EditorUtility.SetDirty(shift);
        }

        void FreightAccess()
        {
            Slab(asphalt,16.6f,0,6,34,0);
            Slab(asphalt,2.65f,-9,27.3f,5,0);
            foreach (int side in new[]{-1,1})
            {
                Slab(ivory,2.65f,-9+side*2.36f,21.8f,.1f,.012f);
                Slab(ivory,16.6f+side*2.85f,0,.1f,34,.012f);
            }
            for(int i=-8;i<=8;i++) if (i != -5 && i != -4)
                Slab(ivory,16.6f,i*2,.14f,1,.015f);
            for(int i=-3;i<=3;i++) Slab(ivory,16.6f+i*.76f,-9,.42f,2.3f,.02f);
            Slab(navy,10,3,6,5.3f,.05f);
            foreach(int side in new[]{-1,1})
            {
                Slab(gold,10+side*2.92f,3,.16f,5.3f,.075f);
                Slab(gold,10,3+side*2.56f,6,.16f,.075f);
                Slab(gold,10+side*.42f,3,.98f,.24f,.08f,side*35);
            }
        }

        void MarketKiosk()
        {
            B(green,0,0,2,2.9f,2.2f,1.6f);
            B(navy,0,.8f,1.18f,2.36f,1,.1f);
            B(ivory,0,.76f,1,2.6f,.13f,.52f);
            B(lawn,0,2.2f,2,3.18f,.36f,1.94f);
            Cap(leaf,0,2.52f,2,3.34f,.13f,2.04f);
            ProductBoard(Kiosk.Market,leaf,2.65f,2);
            Block(0,2,2.9f,2.5f,1.6f);
            C(ivory,0,.035f,0,1.15f,.025f,1.15f,16);
            C(green,0,.06f,0,1.04f,.025f,1.04f,16);
            foreach(int side in new[]{-1,1}) Slab(ivory,side*.24f,0,.65f,.16f,.1f,side*40);
        }
    }
}
