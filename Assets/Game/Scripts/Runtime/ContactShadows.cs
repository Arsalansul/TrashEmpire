using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrashEmpire
{
    // One shared transparent mesh, no projectors, depth textures or extra cameras.
    internal sealed class ContactShadows : MonoBehaviour
    {
        static ContactShadows current;
        readonly List<(Transform actor, Vector2 radius, bool plane)> actors = new();
        readonly List<Vector3> points = new();
        readonly List<Vector2> uv = new();
        readonly List<int> indices = new();
        Mesh mesh;
        Material material;
        Camera view;

        internal static void Setup(CityShift city, Camera camera)
        {
            var go = new GameObject("Contact shadows",typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(city.transform,true);
            var batch = current = go.AddComponent<ContactShadows>();
            batch.view = camera;
            batch.mesh = new Mesh { name="Contact ellipses" };
            batch.mesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh = batch.mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            batch.material = new Material(Resources.Load<Shader>("ContactShade"));
            renderer.sharedMaterial = batch.material;
            foreach (Transform truck in city.deliveryVan.parent)
                if (truck.GetComponent<MeshFilter>()) Vehicle(truck);
            Vehicle(city.salvageTow);
        }

        internal static void Person(Transform actor)
        {
            if (current) current.actors.Add((actor,new Vector2(.79f,.58f),false));
        }

        internal static void Vehicle(Transform actor, bool plane=false)
        {
            if (!current || !actor) return;
            var filter = actor.GetComponent<MeshFilter>();
            var e = filter ? filter.sharedMesh.bounds.extents : Vector3.one;
            current.actors.Add((actor,new Vector2(e.x*1.42f,e.z*1.34f),plane));
        }

        void LateUpdate()
        {
            var cam = view.transform;
            var center = cam.position - cam.forward*(cam.position.y/cam.forward.y);
            float range = view.orthographicSize * (view.aspect+1) + 10;
            points.Clear();
            foreach(var (actor, radius, plane) in actors)
            {
                if (!actor || !actor.gameObject.activeInHierarchy) continue;
                var p=actor.position;
                if ((p-center).sqrMagnitude>range*range) continue;
                var scale=actor.lossyScale;
                float fade=plane?Mathf.Clamp01(1-p.y/4f):1;
                if (fade<=0) continue;
                var side=Vector3.ProjectOnPlane(actor.right,Vector3.up).normalized;
                var ahead=Vector3.Cross(side,Vector3.up);
                var x=side*(radius.x*scale.x*fade);
                var z=ahead*(radius.y*scale.z*fade);
                p.y=.155f;
                points.Add(p-x-z); points.Add(p+x-z); points.Add(p+x+z); points.Add(p-x+z);
            }
            if (points.Count != uv.Count)
            {
                uv.Clear(); indices.Clear();
                for(int i=0;i<points.Count;i+=4)
                {
                    uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(Vector2.one); uv.Add(Vector2.up);
                    indices.Add(i); indices.Add(i+1); indices.Add(i+2);
                    indices.Add(i); indices.Add(i+2); indices.Add(i+3);
                }
                mesh.Clear();
                mesh.SetVertices(points);
                mesh.SetUVs(0,uv);
                mesh.SetTriangles(indices,0);
            }
            else mesh.SetVertices(points);
        }

        void OnDestroy()
        {
            if (current==this) current=null;
            Destroy(mesh);
            Destroy(material);
        }
    }
}
