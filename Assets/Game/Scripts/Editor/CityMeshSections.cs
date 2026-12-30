using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TrashEmpire.Editor
{
    // Runs on the temporary player scene, before Unity combines static renderers.
    // The original scene, mesh assets, colliders and sun bake stay untouched.
    internal sealed class CityMeshSections : System.IDisposable
    {
        const string City = "Assets/Game/Scenes/City.unity";
        readonly string folder = "Assets/CityBuild_" + System.Guid.NewGuid().ToString("N");

        public string Prepare(string path)
        {
            if (path != City) return path;
            var copy = folder + "/City.unity";
            AssetDatabase.CreateFolder("Assets", System.IO.Path.GetFileName(folder));
            if (!AssetDatabase.CopyAsset(City, copy)) throw new BuildFailedException("Cannot stage City.");
            var scene = EditorSceneManager.OpenScene(copy, OpenSceneMode.Additive);
            try
            {
                Partition(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new BuildFailedException("Cannot save City sections.");
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
            return copy;
        }

        public void Dispose()
        {
            if (AssetDatabase.IsValidFolder(folder)) AssetDatabase.DeleteAsset(folder);
        }

        static readonly HashSet<string> Sectioned = new()
        {
            "Canal", "Orchard 00", "Orchard 10", "South embankment",
            "Salvage court", "Airport apron", "Sorting works",
            "Freight bypass", "Market lanes"
        };

        void Partition(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            var cache = new Dictionary<Mesh,List<Mesh>>();
            int sources = 0, sections = 0;
            foreach (var root in roots)
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!Sectioned.Contains(filter.name) ||
                    !GameObjectUtility.AreStaticEditorFlagsSet(filter.gameObject, StaticEditorFlags.BatchingStatic) ||
                    !filter.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.enabled ||
                    renderer.isPartOfStaticBatch || renderer.sharedMaterials.Length != 1) continue;
                var original = filter.sharedMesh;
                if (!original) continue;
                if (!cache.TryGetValue(original, out var parts))
                {
                    cache[original] = parts = Split(original);
                    foreach (var part in parts)
                        AssetDatabase.CreateAsset(part, $"{folder}/{cache.Count}_{part.name}.asset");
                }
                if (parts.Count < 2) continue;

                // Reuse the original renderer for the first section.
                filter.sharedMesh = parts[0];
                if (PrefabUtility.IsPartOfPrefabInstance(filter))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
                renderer.ResetLocalBounds();
                for (int i = 1; i < parts.Count; i++)
                {
                    var go = new GameObject(parts[i].name) { layer = filter.gameObject.layer };
                    SceneManager.MoveGameObjectToScene(go, scene);
                    go.transform.SetParent(filter.transform, false);
                    GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                    go.AddComponent<MeshFilter>().sharedMesh = parts[i];
                    var child = go.AddComponent<MeshRenderer>();
                    child.sharedMaterial = renderer.sharedMaterial;
                    child.shadowCastingMode = ShadowCastingMode.Off;
                    child.receiveShadows = false;
                    child.lightProbeUsage = LightProbeUsage.Off;
                    child.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    child.renderingLayerMask = renderer.renderingLayerMask;
                }
                sources++;
                sections += parts.Count;
            }
            if (sources == 0) throw new BuildFailedException("No static city meshes were split.");
            Debug.Log($"City mesh sections: {sources} sources, {sections} renderers.");
        }

        internal static List<Mesh> Split(Mesh source)
        {
            var parts = new List<Mesh>();
            // Daylight meshes have just positions, normals and vertex colours (incl. AO).
            if (!source.isReadable || source.subMeshCount != 1 || source.vertexAttributeCount != 3 ||
                !source.HasVertexAttribute(VertexAttribute.Normal) || !source.HasVertexAttribute(VertexAttribute.Color) ||
                source.GetTopology(0) != MeshTopology.Triangles) return parts;

            var positions = source.vertices;
            var normals = source.normals;
            var colors = source.colors32;
            var indices = source.triangles;
            var detail = new List<int>();
            var large = new List<int>();
            // A single road/ground quad would stretch a small section across the map.
            // Keep large faces intact in their own renderer, never slice their UVs or edges.
            for (int i = 0; i < indices.Length; i += 3)
            {
                var bounds = new Bounds(positions[indices[i]], Vector3.zero);
                bounds.Encapsulate(positions[indices[i+1]]);
                bounds.Encapsulate(positions[indices[i+2]]);
                (Mathf.Max(bounds.size.x, bounds.size.z) > 10 ? large : detail).Add(i);
            }
            if (large.Count > 0) Emit(large);
            if (detail.Count > 0) Divide(detail);
            int count = 0;
            foreach (var part in parts) count += (int)part.GetIndexCount(0);
            if (count != indices.Length) throw new BuildFailedException("Lost geometry in " + source.name);
            return parts;

            void Divide(List<int> faces)
            {
                var bounds = new Bounds(positions[indices[faces[0]]], Vector3.zero);
                foreach (int f in faces)
                    for (int j=0; j<3; j++) bounds.Encapsulate(positions[indices[f+j]]);
                int axis = bounds.size.x >= bounds.size.z ? 0 : 2;
                if (faces.Count <= 1050 || bounds.size[axis] <= 24) { Emit(faces); return; }
                float cut = bounds.center[axis] * 3;
                var left = new List<int>();
                var right = new List<int>();
                foreach (int f in faces)
                {
                    float sum = positions[indices[f]][axis] + positions[indices[f+1]][axis] + positions[indices[f+2]][axis];
                    (sum < cut ? left : right).Add(f);
                }
                if (left.Count == 0 || right.Count == 0) { Emit(faces); return; }
                Divide(left);
                Divide(right);
            }

            void Emit(List<int> faces)
            {
                var lookup = new Dictionary<int,int>();
                var verts = new List<Vector3>();
                var ns = new List<Vector3>();
                var cs = new List<Color32>();
                var tris = new List<int>(3*faces.Count);
                foreach (int f in faces)
                for (int j=0; j<3; j++)
                {
                    int index = indices[f+j];
                    if (!lookup.TryGetValue(index, out int local))
                    {
                        lookup.Add(index, local = verts.Count);
                        verts.Add(positions[index]);
                        ns.Add(normals[index]);
                        cs.Add(colors[index]);
                    }
                    tris.Add(local);
                }
                var mesh = new Mesh { name = source.name + " section " + parts.Count };
                if (verts.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(verts);
                mesh.SetNormals(ns);
                mesh.SetColors(cs);
                mesh.SetTriangles(tris, 0, true);
                parts.Add(mesh);
            }
        }
    }
}
