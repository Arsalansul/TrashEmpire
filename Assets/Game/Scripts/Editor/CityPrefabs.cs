using System;
using UnityEditor;
using UnityEngine;

namespace TrashEmpire
{
    public partial class DistrictBuilder
    {
        static string PrefabPath(string key)
        {
            var folder = key switch
            {
                "Collector" or "Assistant" or "Repair hammer" => "Characters",
                "Plastic" or "Glass" or "Cardboard" or "Discarded bags" or "Tire bundle" or "Pressed scrap" or "Metal ingots" => "Pickups",
                "Truck" => "Vehicles",
                "Supply bin" or "Recycling kiosk" or "Open gates" or "Locked gates" => "Gameplay",
                _ => "Environment"
            };
            return $"{Dir}Prefabs/{folder}/{key}.prefab";
        }

        GameObject Place(string key, float x, float z, Action<GameObject> author)
        {
            var path = PrefabPath(key);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!asset)
            {
                var source = Root(key);
                try
                {
                    author(source);
                    source.isStatic = CityHierarchy.IsScenery(key);
                    asset = PrefabUtility.SaveAsPrefabAsset(source, path);
                    if (!asset) throw new InvalidOperationException(path);
                }
                finally { UnityEngine.Object.DestroyImmediate(source); }
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
            instance.transform.SetParent(district, false);
            instance.transform.localPosition = P(x, 0, z);
            return instance;
        }

        GameObject Bake(string label, Action draw, float x = 0, float z = 0)
        {
            bool truck = label is "Delivery van" or "Hauler" or "Airport service";
            string key = truck ? "Truck" : label;
            var pivot = truck ? P(8, 0, -10) : Vector3.zero;
            var instance = Place(key, x + pivot.x, z + pivot.z, source =>
            {
                group = source;
                draw();
                if (truck)
                {
                    for (int i = 0; i < v.Count; i++) v[i] -= pivot;
                    foreach (var box in source.GetComponents<BoxCollider>()) box.center -= pivot;
                }
                SaveMesh(key);
            });
            instance.name = label;
            return instance;
        }
    }
}
