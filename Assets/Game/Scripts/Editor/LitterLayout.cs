using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TrashEmpire
{
    // Stable ordering preserves pickup IDs from the original level.
    public static class LitterLayout
    {
        const string Source = "Assets/Game/Scripts/Editor/LitterPositions.txt";
        const int Street = 40, Paths = 30, Terrace = 30, Yard = 80;
        static Vector2[] Read() => File.ReadAllLines(Source).Select(line =>
        {
            var xy = line.Split(' ');
            return new Vector2(float.Parse(xy[0],CultureInfo.InvariantCulture),float.Parse(xy[1],CultureInfo.InvariantCulture));
        }).ToArray();

        internal static void Park(ParkPlan p)
        {
            var points = Read();
            p.paths = points.Skip(Street).Take(Paths).ToArray();
            p.terrace = points.Skip(Street+Paths).Take(Terrace).ToArray();
        }

        internal static void Playground(PlaygroundPlan p)
        {
            var origin = new Vector2(p.origin.x,p.origin.z);
            p.litter = Read().Skip(Street+Paths+Terrace).Take(Yard).Select(v => v-origin).ToArray();
        }

        internal static void Residential(CityShift city)
        {
            var points = Read();
            for (int i = 0; i < city.plastic.Length; i++)
            {
                var t = city.plastic[i];
                t.position = new Vector3(points[i].x,t.position.y,points[i].y);
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
            foreach (var parent in city.piles)
            {
                var bags = parent.GetComponent<MeshRenderer>();
                bags.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(bags);
            }
        }

        internal static void Market(CityShift city)
        {
            var points = Read();
            int index = Street + Paths + Terrace + Yard;
            foreach (var section in city.marketPiles)
            {
                section.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(section);
                foreach (Transform parcel in section.transform)
                {
                    var pos = points[index++];
                    parcel.position = new Vector3(pos.x,section.transform.position.y,pos.y);
                    parcel.rotation = Quaternion.Euler(0,index*137.5f,0);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(parcel);
                }
            }
        }

        [MenuItem("Trash Empire/Apply litter layout")]
        public static void Apply()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (Application.isPlaying || scene.isDirty || scene.path != "Assets/Game/Scenes/City.unity")
                throw new System.InvalidOperationException("Open the saved City scene first.");
            var city = Object.FindFirstObjectByType<CityShift>();
            Residential(city);
            Market(city);
            Park(city.config.park);
            Playground(city.config.playground);
            foreach (var plan in new ScriptableObject[] { city.config.park, city.config.playground })
            {
                EditorUtility.SetDirty(plan);
                AssetDatabase.SaveAssetIfDirty(plan);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
