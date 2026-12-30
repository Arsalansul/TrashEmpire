using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System;

namespace TrashEmpire
{
    public partial class DistrictBuilder
    {
        const string LoopDir = Dir + "Art/Meshes/Districts/";
        const int lawn = 0x95d64a, paving = 0xf4c39a, asphalt = 0x606475, navy = 0x304d73;
        Transform district;
        CityShift shift;

        [MenuItem("Trash Empire/Rebuild City 0.2")]
        static void Rebuild()
        {
            var old = SceneManager.GetActiveScene();
            if (old.isDirty || Application.isPlaying || SceneManager.sceneCount != 1 || old.path != Dir + "Scenes/City.unity")
                throw new InvalidOperationException("Open the saved City scene alone first");

            if (EditorUtility.DisplayDialog("City 0.2", "Replace City using existing prefabs? Scene overrides will be lost.", "Rebuild", "Cancel"))
                new DistrictBuilder().Generate(old);
        }
        void Generate(Scene old)
        {
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            mat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "Art/Materials/Daylight.mat");
            if (!AssetDatabase.IsValidFolder(LoopDir.TrimEnd('/'))) AssetDatabase.CreateFolder(Dir + "Art/Meshes", "Districts");
            shift = Root("City Shift").AddComponent<CityShift>();
            shift.config = AssetDatabase.LoadAssetAtPath<ShiftConfig>(Dir + "Configs/Shift.asset");
            district = Root("01 Residential loop").transform;
            Residential(); GroundDetails();
            shift.bottlePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath("Plastic")).transform;
            district = Root("02 Market square").transform;
            district.position = P(0, 0, 44);
            MarketSquare(); CommerceDetails();
            district = Root("03 Industrial estate").transform;
            district.position = P(52, 0, 44);
            Industrial(); PlantDetails();
            district = Root("04 Airport").transform;
            district.position = P(52, 0, 0);
            Airport(); Apron();
            district = Root("Green belt").transform;
            Link();
            var sun = Root("Afternoon").AddComponent<Light>();
            sun.type = LightType.Directional; sun.shadows = LightShadows.None;
            sun.lightmapBakeType = LightmapBakeType.Baked;
            sun.enabled = false;
            sun.transform.rotation = Quaternion.Euler(54, -33, 0);
            var cam = Root("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera"; cam.orthographic = true; cam.orthographicSize = 15.3f;
            cam.transform.rotation = Quaternion.Euler(47, 0, 0);
            cam.transform.position = P(0, 1, 0) - cam.transform.forward * 34;
            cam.farClipPlane = 150; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color32(130, 196, 69, 255);
            shift.gameObject.AddComponent<CityLifetimeScope>().BindCamera(cam);
            CityHierarchy.Apply(scene);
            AddMarket();
            foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)) continue;
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject);
            }
            string path = old.path;
            EditorSceneManager.CloseScene(old, true);
            if (!EditorSceneManager.SaveScene(scene, path)) throw new InvalidOperationException(path);
            BuildIndustry();
            AssetDatabase.SaveAssets();
        }
        GameObject Obj(string label, float x = 0, float z = 0)
        {
            var go = Root(label);
            go.transform.SetParent(district, false); go.transform.localPosition = P(x, 0, z);
            return go;
        }
        void Render(GameObject go, Mesh mesh)
        {
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }
        GameObject Model(string name, float x, float z, float scale = 1, float yaw = 0)
        {
            var go = Place(name, x, z, source =>
            {
                Render(source, AssetDatabase.LoadAssetAtPath<Mesh>(Dir + "Art/Meshes/City/" + name + ".asset"));
                if (name is "Collector" or "Assistant") source.AddComponent<CrewMotion>();
                if (name != "Collector") return;
                var motor = source.AddComponent<CharacterController>();
                motor.radius = .36f;
                motor.height = 2;
                motor.center = Vector3.up;
            });
            go.transform.localScale = Vector3.one * scale;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            return go;
        }
        void SaveMesh(string label)
        {
            string path = LoopDir + label + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh) mesh = new Mesh { name = label };
            mesh.Clear();
            if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v); mesh.SetColors(colors); mesh.SetTriangles(indices, 0); mesh.RecalculateNormals();
            if (EnvironmentLighting.AppliesTo(label)) EnvironmentLighting.Bake(mesh);
            if (!AssetDatabase.Contains(mesh)) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            Render(group, mesh);
            v.Clear(); indices.Clear(); colors.Clear();
        }
        void Slab(int c, float x, float z, float w, float d, float y = .05f, float yaw = 0) => B(c, x, y - .04f, z, w, .04f, d, yaw);
        void Ring(float w, float h, float radius, float width)
        {
            // Rounded corners use the same sample points for pavement, curb and lane.
            var points = new System.Collections.Generic.List<Vector3>();
            var normals = new System.Collections.Generic.List<Vector3>();
            for (int side = 0; side < 4; side++)
            {
                var center = P((side < 2 ? 1 : -1) * (w - radius), 0, (side == 0 || side == 3 ? 1 : -1) * (h - radius));
                for (int i = 0; i <= 10; i++)
                {
                    var n = Quaternion.Euler(0, side * 90 + i * 9, 0) * Vector3.forward;
                    points.Add(center + n * radius); normals.Add(n);
                }
            }
            for (int i = 0; i < points.Count; i++)
            {
                int j = (i + 1) % points.Count;
                void Strip(int color, float span, float y)
                {
                    var a = points[i] + Vector3.up * y; var b = points[j] + Vector3.up * y;
                    Face(color, a + normals[i] * span, b + normals[j] * span, b - normals[j] * span, a - normals[i] * span);
                }
                Strip(paving, width + 1.27f, .041f);
                Strip(ivory, width + .15f, .055f);
                Strip(asphalt, width, .065f);
                var delta = points[j] - points[i];
                float angle = -Mathf.Atan2(delta.z, delta.x) * Mathf.Rad2Deg;
                int count = Mathf.Max(1, Mathf.RoundToInt(delta.magnitude / 1.65f));
                if (i % 11 < 10 && i % 2 == 0) continue;
                for (int k = 0; k < count; k++)
                {
                    var p = points[i] + delta * ((k + .5f) / count);
                    if (Mathf.Min(Mathf.Abs(p.x), Mathf.Abs(p.z)) > 1.45f) Slab(ivory, p.x, p.z, .82f, .093f, .078f, angle);
                }
            }
            foreach (int s in new[] { -1, 1 }) for (int j = -3; j <= 3; j++)
                {
                    Slab(ivory, j * .36f, s * h, .22f, width * 1.87f, .084f);
                    Slab(ivory, s * w, j * .36f, width * 1.87f, .22f, .084f);
                }
        }
        void Lamp(float x, float z)
        {
            C(navy, x, 0, z, .18f, .51f, .11f, 6);
            C(navy, x, .51f, z, .085f, 1.94f, .064f, 6);
            C(0xffebad, x, 2.45f, z, .16f, .43f, .24f, 6);
            C(navy, x, 2.88f, z, .32f, .28f, .045f, 6);
        }
        void Flowers(float x, float z, bool blocking = true)
        {
            B(ivory, x, 0, z, 2, .32f, 1.04f);
            for (int i = -1; i <= 1; i++)
            {
                Bush(x + i * .58f, .29f, z, .5f, leaf);
                Bush(x + i * .58f, .91f, z - .18f, .14f, i == 0 ? gold : ivory);
            }
            if (blocking) Block(x, z, 2, .8f, 1);
        }
        void Fence(float x, float z, int count, bool vertical = false)
        {
            float length = count * .38f;
            for (int i = 0; i < count; i++)
            {
                float t = (i - (count - 1) * .5f) * .38f;
                float a = x + (vertical ? 0 : t), b = z + (vertical ? t : 0);
                B(ivory, a, .08f, b, .2f, .71f, .18f);
                C(ivory, a, .79f, b, .145f, .17f, .02f, 4);
            }
            B(ivory, x, .46f, z, vertical ? .11f : length, .13f, vertical ? length : .11f);
            Block(x, z, vertical ? .18f : length, 1, vertical ? length : .18f);
        }
    }
}
