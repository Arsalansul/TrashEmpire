using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    // Transparent center keeps the worker and the ground visible under the HUD.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class RepairRing : MaskableGraphic
    {
        internal static readonly Color32 Mint=new(52,255,222,255);
        internal static readonly Color32 Amber=new(255,182,46,255);
        Color32 tint;
        float fraction;

        Transform owner;
        Canvas surface;

        internal void Bind(Transform root,Canvas ground)
        {
            owner=root;
            surface=ground;
        }

        void LateUpdate()
        {
            if(!surface) return;
            if(!owner) Destroy(surface.gameObject);
            else surface.enabled=owner.gameObject.activeInHierarchy;
        }

        public void SetProgress(float value,bool edge,bool done)
        {
            Color32 next=done ? new Color32(72,255,117,255) : edge ? Amber : Mint;
            if(fraction==value && tint.Equals(next)) return;
            tint=next;
            fraction=value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var radius=rectTransform.rect.size*.5f;
            Arc(mesh,radius,1,.72f,new Color32(13,28,58,225));
            Arc(mesh,radius*.955f,fraction,.8f,tint);
        }

        static void Arc(VertexHelper mesh,Vector2 radius,float amount,float inner,Color32 tint)
        {
            const int segments=64;
            int count=Mathf.CeilToInt(amount*segments);
            for(int i=0;i<=count;i++)
            {
                float angle=Mathf.Min(amount,i/(float)segments)*Mathf.PI*2;
                var point=new Vector3(radius.x*Mathf.Sin(angle),radius.y*Mathf.Cos(angle));
                int n=mesh.currentVertCount;
                mesh.AddVert(point,tint,Vector2.zero);
                mesh.AddVert(point*inner,tint,Vector2.zero);
                if (i==0) continue;
                mesh.AddTriangle(n-2,n,n-1);
                mesh.AddTriangle(n-1,n,n+1);
            }
        }
    }
}
