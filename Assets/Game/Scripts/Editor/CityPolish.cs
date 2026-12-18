using UnityEditor;
using UnityEngine;

namespace TrashEmpire
{
    public partial class DistrictBuilder
    {
        [MenuItem("Trash Empire/Refresh trees and press")]
        static void UpdateDistricts()
        {
            if (Application.isPlaying) return;
            var b = new DistrictBuilder { mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Art/Materials/Daylight.mat") };
            b.Redraw("North cottages",b.NorthCottages);
            b.Redraw("East villas",()=>b.Villas(1));
            b.Redraw("West villas",()=>b.Villas(-1));
            b.Redraw("Street furniture",b.StreetFurniture);
            b.Redraw("Orchard 00",()=>b.DrawOrchard(0));
            b.Redraw("Orchard 10",()=>b.DrawOrchard(1));
            b.Redraw("Twin press",b.Press);
            b.InstallRam();
            AssetDatabase.SaveAssets();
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
