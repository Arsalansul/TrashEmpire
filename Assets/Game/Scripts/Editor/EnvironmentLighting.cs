using UnityEditor;
using UnityEngine;

namespace TrashEmpire
{
    // Local occlusion travels with prefab instances. Alpha stores visibility, not opacity.
    internal static class EnvironmentLighting
    {
        public static bool AppliesTo(string name) => name is
            "North cottages" or "East villas" or "West villas" or "Garden" or "Street furniture" or
            "Corner services" or "Market recycling" or "Playground sales" or "Metal exchange" or
            "Air freight" or "Plant shell" or "Supermarket facade" or "Dispatch garage" or
            "Glass sorter" or "Crate molder" or "Twin press" or "Restoration garage" or
            "Maintenance hangar" or "Hydraulic baler" or "Scrap furnace" or "Air traffic control" or
            "Recovery truck" or "Tire rack" or "Truck" or "Loader cart" or "Shopping carts" or "Orchard 00" or "Orchard 10" or "Canal";

        public static void Bake(Mesh mesh)
        {
            var positions=mesh.vertices;
            var normals=mesh.normals;
            var colors=mesh.colors32;
            if (positions.Length==0 || colors.Length!=positions.Length || normals.Length!=positions.Length) return;
            var probe=new GameObject("Local occlusion probe") { hideFlags=HideFlags.HideAndDontSave };
            try
            {
                var surface=probe.AddComponent<MeshCollider>();
                surface.sharedMesh=mesh;
                const int samples=32;
                const float radius=1.45f;
                var directions=new Vector3[samples];
                for(int j=0;j<samples;j++){
                    float y=(j+.5f)/samples;
                    float r=Mathf.Sqrt(1-y*y);
                    directions[j]=new Vector3(r*Mathf.Cos(j*2.399963f),y,r*Mathf.Sin(j*2.399963f));
                }
                for(int i=0;i<positions.Length;i++){
                    var n=normals[i];
                    var start=positions[i]+n*.035f;
                    float blocked=0,total=0;
                    foreach(var dir in directions){
                        float weight=Vector3.Dot(n,dir);
                        if(weight<=0) continue;
                        total+=weight;
                        if(surface.Raycast(new Ray(start,dir),out var hit,radius))
                            blocked+=weight*(1-hit.distance/radius);
                    }
                    colors[i].a=(byte)Mathf.RoundToInt(255-223*blocked/Mathf.Max(1,total));
                }
                mesh.colors32=colors;
            }
            finally { Object.DestroyImmediate(probe); }
        }
    }

    public partial class DistrictBuilder
    {
        [MenuItem("Trash Empire/Bake environment lighting")]
        public static void BakeEnvironment()
        {
            if(Application.isPlaying) return;
            foreach(var id in AssetDatabase.FindAssets("t:Mesh",new[]{LoopDir.TrimEnd('/')})){
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(id));
                if(!mesh || !EnvironmentLighting.AppliesTo(mesh.name)) continue;
                EnvironmentLighting.Bake(mesh);
                EditorUtility.SetDirty(mesh);
                AssetDatabase.SaveAssetIfDirty(mesh);
            }
        }
    }
}
