using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TrashEmpire.Editor
{
    // The city uses vertex colours, shared meshes and no lightmap UVs. Bake the
    // fixed sun in projected world space, and the face colours in normal space.
    internal static class CitySunBake
    {
        const string Art = "Assets/Game/Art/";
        const int W = 4096, H = 3072;
        const float Width = 192, Depth = 160, Height = 16;
        static readonly HashSet<string> permanent = new()
        {
            "Air freight","Air traffic control","Airport apron",
            "Canal","Corner services","Depot crossing","Dispatch garage","East villas",
            "Freight access","Freight bypass","Garden","Hydraulic baler","Industrial plaza",
            "Maintenance hangar","Market lanes","Market pallet storage","Market recycling",
            "Metal exchange","North cottages","Orchard 00","Orchard 10","Orchard 01","Orchard 11",
            "Parasol table","Park bench","Park cafe","Park fountain","Park oak","Plant shell",
            "Recycling kiosk","Recycling yard","Restoration garage","Ring street",
            "Salvage court","Scrap furnace","Shopping carts","Sorting works","Sorting yard",
            "South embankment","Street furniture","Supermarket facade","Supply bin","Terminal","West villas"
        };

        [MenuItem("Tools/Trash Empire/Bake City Sun")]
        public static void Bake()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (Application.isPlaying || scene.path != "Assets/Game/Scenes/City.unity" || scene.isDirty)
                throw new InvalidOperationException("Open the saved City scene outside Play mode.");
            var sun = GameObject.Find("Afternoon").GetComponent<Light>();
            var dir = -sun.transform.forward;
            var view = -Camera.main.transform.forward;
            var slope = new Vector2(dir.x,dir.z)/dir.y;
            var data = new byte[W*H];
            int count = 0;
            void BakeMesh(Mesh mesh, Matrix4x4 matrix)
            {
                var vertices = mesh.vertices;
                for (int i=0; i<vertices.Length; ++i)
                {
                    var p = matrix.MultiplyPoint3x4(vertices[i]);
                    vertices[i] = new Vector3((p.x-slope.x*p.y+80)*W/Width-.5f,
                        (p.z-slope.y*p.y+58)*H/Depth-.5f,p.y);
                }
                var indices = mesh.triangles;
                for (int i=0; i<indices.Length; i+=3)
                    Raster(data,vertices[indices[i]],vertices[indices[i+1]],vertices[indices[i+2]]);
                count++;
            }
            foreach (var root in scene.GetRootGameObjects())
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!permanent.Contains(filter.name) || !filter.gameObject.activeInHierarchy) continue;
                BakeMesh(filter.sharedMesh,filter.transform.localToWorldMatrix);
            }

            // The playground is instantiated at runtime. Project only permanent
            // geometry, excluding purchases, cargo, gates and removable seats.
            var plan = UnityEngine.Object.FindFirstObjectByType<CityShift>().config.playground;
            Transform BakePrefab(Transform source, Vector3 local)
            {
                var placement = Matrix4x4.TRS(plan.origin + local, source.localRotation, source.localScale);
                foreach (var filter in source.GetComponentsInChildren<MeshFilter>(true))
                {
                    var relative = source.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                    BakeMesh(filter.sharedMesh, placement * relative);
                }
                return source;
            }
            Playground.PlaceScenery(plan, BakePrefab);
            // The round canopy spins around its fixed centre.
            BakePrefab(plan.ride, plan.carousel);
            if (count < 20) throw new InvalidOperationException("Incomplete city.");
            var shadow = new Texture2D(W,H,TextureFormat.R8,false,true);
            shadow.LoadRawTextureData(data);
            shadow.Apply();
            var palette = new Texture2D(128,128,TextureFormat.RGBA32,false,true);
            var halfway=(dir+view).normalized;
            for(int y=0;y<128;y++)
            for(int x=0;x<128;x++)
            {
                // Octahedral normal map. Match the original Daylight vertex response.
                float u=2*(x+.5f)/128-1, v=2*(y+.5f)/128-1;
                var n=new Vector3(u,v,1-Mathf.Abs(u)-Mathf.Abs(v));
                if(n.z<0) { n.x=(1-Mathf.Abs(v))*Mathf.Sign(u); n.y=(1-Mathf.Abs(u))*Mathf.Sign(v); }
                n.Normalize();
                var light=Vector3.Lerp(new Vector3(.39f,.28f,.23f),new Vector3(.52f,.61f,.76f),n.y*.5f+.5f)
                    +new Vector3(.84f,.69f,.49f)*Mathf.Clamp01(Vector3.Dot(n,dir)*.94f+.06f);
                palette.SetPixel(x,y,new Color(light.x*.5f,light.y*.5f,light.z*.5f,Mathf.Pow(Mathf.Clamp01(Vector3.Dot(n,halfway)),16)));
            }
            palette.Apply();
            var mat=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/Daylight.mat");
            mat.SetTexture("_CityLight",Store(palette,"CityLight"));
            mat.SetTexture("_CityShade",Store(shadow,"CityShade"));
            mat.SetVector("_Projection",new Vector4(slope.x,slope.y,1/Width,1/Depth));
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            sun.shadows=LightShadows.None;
            sun.lightmapBakeType=LightmapBakeType.Baked;
            sun.enabled=false;
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save City.");
            Debug.Log($"City sun baked from {count} permanent meshes.");
        }

        static Texture2D Store(Texture2D tex,string name)
        {
            tex.wrapMode=TextureWrapMode.Clamp;
            tex.filterMode=FilterMode.Bilinear;
            tex.name=name;
            var path=Art+name+".asset";
            var old=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(!old) { AssetDatabase.CreateAsset(tex,path); return tex; }
            EditorUtility.CopySerialized(tex,old);
            UnityEngine.Object.DestroyImmediate(tex);
            EditorUtility.SetDirty(old);
            AssetDatabase.SaveAssetIfDirty(old);
            return old;
        }

        static void Raster(byte[] data,Vector3 a,Vector3 b,Vector3 c)
        {
            if(a.z<.16f && b.z<.16f && c.z<.16f) return;
            int x0=Math.Max(0,Mathf.CeilToInt(Mathf.Min(a.x,Mathf.Min(b.x,c.x))));
            int x1=Math.Min(W-1,Mathf.FloorToInt(Mathf.Max(a.x,Mathf.Max(b.x,c.x))));
            int y0=Math.Max(0,Mathf.CeilToInt(Mathf.Min(a.y,Mathf.Min(b.y,c.y))));
            int y1=Math.Min(H-1,Mathf.FloorToInt(Mathf.Max(a.y,Mathf.Max(b.y,c.y))));
            b-=a; c-=a;
            float det=b.x*c.y-b.y*c.x;
            if(Mathf.Abs(det)<.00001f) return;
            float inv=1/det;
            for(int y=y0;y<=y1;y++)
            for(int x=x0;x<=x1;x++)
            {
                float u=((x-a.x)*c.y-(y-a.y)*c.x)*inv;
                float v=((y-a.y)*b.x-(x-a.x)*b.y)*inv;
                if(u<0 || v<0 || u+v>1) continue;
                int h=Mathf.RoundToInt((a.z+u*b.z+v*c.z)*255/Height);
                int k=y*W+x;
                if(h>data[k]) data[k]=(byte)Math.Min(255,h);
            }
        }
    }
}
