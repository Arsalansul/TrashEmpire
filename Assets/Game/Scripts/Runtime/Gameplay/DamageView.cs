using System.Collections.Generic;
using UnityEngine;

namespace TrashEmpire
{

// Keep colliders, interaction points and production state intact while replacing the visual shell.
internal sealed class DamageView : System.IDisposable
{
    readonly CityUpkeep upkeep;
    readonly Transform root;
    readonly Material material;
    readonly Renderer[][] shells=new Renderer[7][];
    readonly Transform[] effects=new Transform[7];
    readonly int[] stages=new int[7];
    readonly Mesh cracks, debris, smoke;

    public DamageView(CityShift city,CityUpkeep upkeep,Playground yard,FactorySession factory)
    {
        this.upkeep=upkeep;
        root=new GameObject("District damage").transform;
        root.SetParent(city.transform,false);
        shells[2]=yard.PressView.GetComponentsInChildren<Renderer>(true);
        shells[4]=factory.SorterView.GetComponentsInChildren<Renderer>(true);
        shells[5]=yard.RideView.GetComponentsInChildren<Renderer>(true);
        material=yard.PressView.GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
        foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
            if(r.gameObject.scene!=city.gameObject.scene) continue;
            if(r.name=="Plant shell") shells[0]=new Renderer[]{r};
            if(r.name=="Park fountain") shells[1]=new Renderer[]{r};
        }
        cracks=Build(0);
        debris=Build(1);
        smoke=Build(2);
    }

    static Mesh Build(int kind)
    {
        var vertices=new List<Vector3>();
        var colors=new List<Color32>();
        var indices=new List<int>();
        void Box(Vector3 center,Vector3 size,Quaternion rotation,Color32 color){
            foreach(var normal in new[]{Vector3.up,Vector3.down,Vector3.left,Vector3.right,Vector3.forward,Vector3.back}){
                Vector3 a=normal.y==0?Vector3.up:Vector3.right;
                Vector3 b=Vector3.Cross(normal,a);
                int n=vertices.Count;
                foreach(var v in new[]{normal-a-b,normal+a-b,normal+a+b,normal-a+b}){
                    vertices.Add(center+rotation*Vector3.Scale(size*.5f,v));
                    colors.Add(color);
                }
                indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
        }
        Color32 dark=new(28,26,32,255);
        if(kind==0){
            for(int i=0;i<5;i++){
                float angle=72*i;
                for(int j=0;j<3;j++){
                    var q=Quaternion.Euler(0,angle,0);
                    Box(q*new Vector3(j==1?.08f:0,0,.22f+j*.37f),new Vector3(.075f,.045f,.49f),
                        q*Quaternion.Euler(0,j==1?-32:32,0),dark);
                }
            }
        }else if(kind==1){
            var random=new System.Random(32);
            for(int i=0;i<44;i++){
                float radius=(float)random.NextDouble();
                var pos=Quaternion.Euler(0,137*i,0)*new Vector3(0,.1f+.5f*(1-radius),radius);
                Box(pos,new Vector3(.51f,.34f,.38f),Quaternion.Euler(i*13,i*71,i*37),
                    i%4==0?new Color32(178,72,31,255):i%2==0?dark:new Color32(95,90,86,255));
            }
            for(int i=-1;i<=1;i+=2)
                Box(new Vector3(0,.76f,-.64f),new Vector3(1.12f,.14f,.12f),Quaternion.Euler(0,0,i*36),new Color32(255,108,6,255));
        }else{
            Box(Vector3.zero,Vector3.one,Quaternion.Euler(27,37,12),new Color32(65,68,78,255));
        }
        var mesh=new Mesh{name="Damage "+kind};
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(indices,0);
        mesh.RecalculateNormals();
        return mesh;
    }

    Transform Part(Transform parent,Mesh mesh){
        var t=new GameObject(mesh.name).transform;
        t.SetParent(parent,false);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
        return t;
    }

    public void Tick(float time){
        for(int area=0;area<ResidentState.Areas;area++){
            var d=upkeep.State.districts[area];
            int slot=d.AmenityDown?area+3:area;
            // Clear the other target when switching between an amenity and a facility.
            if(area==2 || area==3) Set(d.AmenityDown?area:area+3,area,0,time);
            int stage=!d.broken?0:d.ruined?2:d.brokenSeconds>=upkeep.Plan.smokeSeconds?1:0;
            Set(slot,area,stage,time);
        }
    }

    void Set(int slot,int area,int stage,float time){
        var t=effects[slot];
        if(stages[slot]!=stage){
            stages[slot]=stage;
            if(t) Release(t.gameObject);
            Vector3 center=upkeep.Site(area);
            float size=1.5f, height=1;
            if(shells[slot] is {Length:>0} renderers){
                var bounds=renderers[0].bounds;
                foreach(var r in renderers){
                    bounds.Encapsulate(r.bounds);
                    r.forceRenderingOff=stage==2;
                }
                center=bounds.center;
                size=Mathf.Clamp(Mathf.Max(bounds.extents.x,bounds.extents.z),1,4);
                height=bounds.max.y;
            }
            if(stage==0) return;
            t=effects[slot]=Part(root,stage==2?debris:cracks);
            center.y=stage==2?.16f:height+.05f;
            t.position=center;
            t.localScale=new Vector3(size,1,size);
            if(stage==1) for(int j=0;j<4;j++) Part(t,smoke);
        }
        if(stage!=1) return;
        for(int j=0;j<t.childCount;j++){
            float u=Mathf.Repeat(time/upkeep.Plan.smokeCycle+j*.25f,1);
            var puff=t.GetChild(j);
            puff.localPosition=new Vector3(.25f*u,2.7f*u,0);
            float scale=.65f*Mathf.Sin(u*Mathf.PI);
            puff.localScale=new Vector3(scale/t.localScale.x,scale,scale/t.localScale.z);
        }
    }

    static void Release(Object obj){
        if(Application.isPlaying) Object.Destroy(obj);
        else Object.DestroyImmediate(obj);
    }

    public void Dispose(){
        foreach(var group in shells) if(group!=null) foreach(var r in group) if(r) r.forceRenderingOff=false;
        if(root) Release(root.gameObject);
        Release(cracks);
        Release(debris);
        Release(smoke);
    }
}
}
