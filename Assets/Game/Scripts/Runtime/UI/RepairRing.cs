using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    // Transparent center keeps the worker and the ground visible under the HUD.
    internal sealed class RepairRing : MaskableGraphic
    {
        float fraction;

        public void SetProgress(float value)
        {
            if (fraction==value) return;
            fraction=value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var radius=rectTransform.rect.size*.5f;
            Arc(mesh,radius,1,.72f,new Color32(13,28,58,225));
            Arc(mesh,radius*.955f,fraction,.8f,new Color32(94,255,135,255));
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
