#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TrashEmpire {
public partial class DistrictBuilder {
 const string Dir="Assets/Game/";
 const int ivory=0xfff6df, dark=0x354459, gold=0xffb91f, teal=0x13b6aa,
 green=0x93cf48, leaf=0x47ac42, wood=0xb46234, blue=0x51c4ec, red=0xf26437;
 readonly List<Vector3> v=new();
 readonly List<Color32> colors=new();
 readonly List<int> indices=new();
 Material mat;
 GameObject group;
 Scene scene;
 static Vector3 P(float x,float y,float z)=>new(x,y,z);
 void Face(int c,params Vector3[] points){
    int start=v.Count;
    var col=new Color((c>>16)/255f,((c>>8)&255)/255f,(c&255)/255f);
    if(QualitySettings.activeColorSpace==ColorSpace.Linear) col=col.linear;
    foreach(var p in points){v.Add(p); colors.Add(col);}
    for(int i=2;i<points.Length;i++){indices.Add(start);indices.Add(start+i-1);indices.Add(start+i);}
 }
 // Footprint coordinates use the bottom centre.
 void B(int c,float x,float y,float z,float w,float h,float d,float yaw=0,float tilt=0){
    var r=Quaternion.Euler(0,yaw,tilt);
    Vector3 A(int i)=>P(x,y+h/2,z)+r*P((i%2-.5f)*w,((i>>1)%2-.5f)*h,((i>>2)-.5f)*d);
    void Q(int a,int b,int e,int f)=>Face(c,A(a),A(b),A(e),A(f));
    Q(0,2,3,1);Q(4,5,7,6);Q(0,4,6,2);Q(1,3,7,5);Q(2,6,7,3);Q(0,1,5,4);
 }
 void C(int c,float x,float y,float z,float radius,float height,float top,int n=10,bool wheel=false){
    var o=P(x,y,z);
    Vector3 V(int i,float r,float h){
        float a=i*2*Mathf.PI/n;
        var p=P(Mathf.Sin(a)*r,h,Mathf.Cos(a)*r);
        return o+(wheel?Quaternion.Euler(0,0,-90)*p:p);
    }
    for(int i=0;i<n;i++){
        var a=V(i,radius,0);var b=V(i+1,radius,0);
        var e=V(i+1,top,height);var f=V(i,top,height);
        Face(c,a,b,e,f);
        Face(c,V(0,0,height),f,e);
        Face(c,o,b,a);
    }
 }
 void Bush(float x,float y,float z,float s,int c){
    C(c,x,y,z,s*.57f,s*.74f,s,7);
    C(c,x,y+s*.74f,z,s,s*.66f,s*.52f,7);
 }
 void Tree(float x,float z,float s=1){
    C(wood,x,0,z,.29f,2*s,.18f,7);
    Bush(x,1.35f*s,z,1.48f*s,leaf);
    Bush(x+.32f*s,2.38f*s,z,1.08f*s,green);
    Bush(x-.83f*s,1.8f*s,z,.74f*s,0x77c634);
    Block(x,z,.6f,2,.6f);
 }
 void Block(float x,float z,float w,float h,float d){
    var b=group.AddComponent<BoxCollider>();b.center=P(x,h/2,z);b.size=P(w,h,d);
 }
 GameObject Root(string name){
    var go=new GameObject(name);SceneManager.MoveGameObjectToScene(go,scene);return go;
 }
 void Part(string name,System.Action draw){
    group=refreshLayout?GameObject.Find(name):null;
    if(!group) group=Root(name);
    else foreach(var box in group.GetComponents<BoxCollider>()) Object.DestroyImmediate(box);
    draw();
    var filter=group.GetComponent<MeshFilter>();
    var mesh=filter?filter.sharedMesh:new Mesh{name=name};
    mesh.Clear();
    mesh.SetVertices(v);mesh.SetColors(colors);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
    if(filter) EditorUtility.SetDirty(mesh);
    else {
    AssetDatabase.CreateAsset(mesh,Dir+"Art/Meshes/City/"+name+".asset");
    group.AddComponent<MeshFilter>().sharedMesh=mesh;
    group.AddComponent<MeshRenderer>().sharedMaterial=mat;
    }
    v.Clear();colors.Clear();indices.Clear();
 }
 void House(float x,float z,int paint,int roof){
    B(paint,x,0,z,6,4.7f,5);Block(x,z,6,5,5);
    B(ivory,x,2.3f,z,6.1f,.19f,5.1f);
    B(wood,x,0,z-2.55f,1.12f,2,.16f);
    B(ivory,x,0,z-2.85f,1.7f,.17f,.65f);
    B(gold,x+.36f,1,z-2.65f,.14f,.14f,.12f);
    foreach(int side in new[]{-1,1}){
        B(roof,x+side*1.65f,5.28f,z,3.98f,.3f,5.75f,0,-side*26);
        for(int i=0;i<3;i++)
            B(roof,x+side*(.6f+i*1.06f),5.87f-i*.52f,z,1.36f,.25f,5.82f,0,-side*26);
        for(int j=0;j<2;j++){
            float a=x+side*1.8f,b=.7f+j*2.35f;
            B(ivory,a,b,z-2.53f,1.5f,1.36f,.16f);
            B(0x398fb1,a,b+.13f,z-2.63f,1.24f,1.1f,.09f);
            B(ivory,a,b,z-2.7f,.09f,1.28f,.07f);
            B(ivory,a,b,z-2.7f,1.7f,.13f,.42f);
        }
    }
    Face(paint,P(x-3,4.67f,z-2.5f),P(x,6.22f,z-2.5f),P(x+3,4.67f,z-2.5f));
    B(paint,x+2,4.7f,z+.8f,.77f,1.6f,.76f);
    B(ivory,x+2,6.3f,z+.8f,.94f,.23f,.95f);
 }
 void Streets(){
    B(green,0,-.55f,0,90,.5f,75);
    Block(0,0,80,.1f,65);
    group.GetComponent<BoxCollider>().center=P(0,-.05f,0);
    B(0x736f78,0,-.21f,1,80,.21f,5);
    for(int i=-30;i<=30;i+=3)if(Mathf.Abs(i)>2 && Mathf.Abs(i+9)>2 && Mathf.Abs(i)<29)B(ivory,i,0,1,1.52f,.01f,.13f);
    for(int i=-3;i<=3;i++)B(ivory,0,0,1+i*.58f,2.7f,.015f,.33f);
    for(int i=-3;i<=3;i++)B(ivory,-9,0,1+i*.58f,2.7f,.015f,.33f);
    B(0xc4a699,0,-.12f,5.6f,55,.16f,4.2f);
    B(0xb49f94,0,-.12f,-10,55,.16f,17);
    for(int i=-18;i<=18;i++){
        float x=i*1.5f;
        for(int j=0;j<3;j++)B((i+j)%3==0?0xf9cfad:0xf2c49e,x,.04f,4.2f+j*1.4f,1.47f,.035f,1.37f);
        foreach(float z in new[]{3.53f,-1.53f})B(ivory,x,0,z,1.47f,.14f,.29f);
    }
    for(int i=-20;i<=20;i+=4){
        B(0xf3d274,i,.001f,-4,.1f,.05f,4);
    }
    for(int i=-3;i<=0;i++)House(-2+i*7,11,i%2==0?0xffdc92:0x9fe0d3,i%2==0?red:dark);
    for(int i=-6;i<=6;i++)Tree(i*4,16,1.4f);
    foreach(int x in new[]{-19,-12,-5,2,17,21}){
        Tree(x,7.8f);
        if(x==-5)continue;
        C(dark,x,0,4,.12f,3,.08f);
        C(dark,x,0,4,.25f,.55f,.15f);
        C(0xffed92,x,3,4,.22f,.52f,.29f,6);
        C(dark,x,3.52f,4,.39f,.31f,.04f,6);
    }
 }
 void Park(){
    C(0xf4cbad,9,0,10,5.6f,.09f,5.6f,32);
    C(ivory,9,.09f,10,2.45f,.46f,2.58f,24);
    C(blue,9,.55f,10,2.32f,.04f,2.32f,24);
    C(ivory,9,.59f,10,.64f,1,.29f);
    C(ivory,9,1.59f,10,.35f,.48f,1.29f,16);
    C(blue,9,2.07f,10,1.2f,.05f,1.2f,16);
    C(blue,9,2.12f,10,.25f,1.17f,.08f);
    Block(9,10,4,2,4);
    for(int i=0;i<8;i++){
        float angle=i*45;
        var p=P(9,0,10)+Quaternion.Euler(0,angle,0)*Vector3.right*1.4f;
        B(blue,p.x,.53f,p.z,.115f,1.65f,.115f,angle,17);
    }
    foreach(int x in new[]{4,14}){
        Tree(x,12);Tree(x+1,14);
        for(int j=0;j<4;j++)B(wood,x,.56f,7+j*.19f,2.5f,.14f,.16f);
        for(int j=0;j<2;j++){
            B(wood,x,.88f+j*.29f,7.65f,2.5f,.24f,.13f);
            B(dark,x-1+2*j,0,7.36f,.15f,.6f,.7f);
            B(dark,x-1+2*j,0,7.74f,.12f,1.36f,.12f);
        }
        Block(x,7.36f,2.5f,1,.8f);
        for(int i=0;i<8;i++){
            float a=x-2+i*.55f;
            Bush(a,.05f,5.7f,.6f,leaf);
            Bush(a,.78f,5.55f,.18f,i%2==0?gold:0xff7086);
        }
    }
 }
 void Depot(float x,float z,int color){
    B(color,x,0,z,5,3.3f,4);Block(x,z,5,3,4);
    B(ivory,x,3,z,5.25f,.2f,4.24f);
    for(int i=-1;i<=1;i++)B(color,x+i,3.65f,z, .8f,.13f,2.4f);
    B(gold,x,3.2f,z,5.52f,.45f,4.4f);
    B(dark,x,0,z-2,3.86f,2.7f,.17f);
    for(int i=0;i<5;i++)B(0x728398,x,2.38f-i*.24f,z-2.11f,3.67f,.21f,.1f);
    for(int i=-2;i<=2;i++)B(i%2==0?color:ivory,x+i*.95f,2.69f,z-2.51f,.95f,.25f,1.24f);
    for(int i=-1;i<=1;i++)B(blue,x+i,1.66f,z-2.21f,.85f,.48f,.1f);
    if(x==-14){x=-10;z=1;}
    B(leaf,x,.05f,z-4,3.6f,.08f,2.65f);
    B(ivory,x,.13f,z-4,3.38f,.04f,2.43f);
    B(0x85ef32,x,.17f,z-4,3.18f,.04f,2.24f);
    for(int i=0;i<3;i++){
        float a=i*120;
        var pos=P(x,0,z-4)+Quaternion.Euler(0,a,0)*Vector3.forward*.49f;
        B(ivory,pos.x,.21f,pos.z,.93f,.04f,.23f,a);
        B(ivory,pos.x+.38f*Mathf.Cos(a*Mathf.Deg2Rad),.21f,pos.z-.38f*Mathf.Sin(a*Mathf.Deg2Rad),.39f,.04f,.26f,a-46);
    }
 }
 void Conveyor(){
    const float z=-11;
    B(dark,-3,.68f,z,15,.36f,1.52f);
    Block(-3,z,15,1,1.6f);
    for(int i=-10;i<=4;i++){
        B(0x738095,i,1.04f,z,.92f,.1f,1.47f);
        B(blue,i,1.14f,z,.74f,i<0?.29f:.83f,.92f);
        B(ivory,i,1.14f,z,.11f,i<0?.31f:.85f,.94f);
        if(i%2==0)B(dark,i,0,z,.21f,.71f,1.33f);
    }
 }
 void Machine(int x){
    const float z=-11;
    {
        int c=x==-8?teal:gold;
        Block(x,z,3,4,3);
        foreach(int side in new[]{-1,1}){
            B(c,x,0,z+side*1.25f,2.75f,3.62f,.72f);
            B(dark,x,0,z+side*1.25f,3,.42f,.96f);
            B(ivory,x,2.76f,z+side*1.25f,2.9f,.2f,.81f);
        }
        B(c,x,3.4f,z,3.1f,.57f,3.46f);
        B(dark,x,1.43f,z-1.66f,1.67f,.87f,.21f);
        for(int i=-1;i<=1;i++)C(i==0?green:red,x+i*.48f,1.71f,z-1.8f,.14f,.29f,.14f);
        if(x==-8){
            C(gold,x,3.97f,z,1.14f,1.03f,2,8);
            C(dark,x,5,z,1.78f,.05f,1.78f,8);
            for(int i=-2;i<=2;i++)for(int j=-1;j<=1;j++)
                Bush(x+i*.53f,5,z+j*.58f,.33f,blue);
        }else{
            C(dark,x,3.97f,z,.64f,.74f,.64f);
            C(gold,x,4.71f,z,.85f,.48f,.85f);
        }
    }
 }
 void Truck(){
    B(ivory,8,1.45f,-13.35f,2.52f,1.95f,.16f);
    for(int i=0;i<5;i++)B(dark,8,1.62f+i*.34f,-13.46f,2.24f,.2f,.17f);
    B(dark,8,.6f,-10,3,.63f,6.6f);Block(8,-10,3,3,7);
    B(teal,8,1.23f,-11,3.15f,2.49f,4.66f);
    B(ivory,8,1.24f,-7.55f,3,2.12f,2);
    B(dark,8,2,-6.53f,2.72f,1.1f,.12f);
    B(gold,8,3.36f,-7.5f,.9f,.24f,.41f);
    for(int i=-1;i<=1;i++)B(ivory,8,1.22f,-11+i*1.68f,3.23f,2.55f,.15f);
    foreach(int side in new[]{-1,1}){
        B(dark,8+side*1.49f,2,-7.5f,.1f,1.11f,1.6f);
        B(gold,8+side,1.35f,-6.52f,.65f,.34f,.15f);
        foreach(float z in new[]{-12.1f,-10.6f,-7.65f}){
            C(dark,7.77f+side*1.42f,.74f,z,.71f,.46f,.71f,12,true);
            C(0x8797a2,7.74f+side*1.42f,.74f,z,.36f,.52f,.36f,12,true);
        }
    }
 }
 [MenuItem("Trash Empire/Create district")]
 public static void Build()=>new DistrictBuilder().Create();
 void Create(){
    string path=Dir+"Scenes/City.unity";
    if(System.IO.File.Exists(path) || System.IO.File.Exists(Dir+"Art/Materials/Daylight.mat")){
        Debug.LogWarning("City assets already exist. Creation skipped to preserve edits.");
        return;
    }
    scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
    SceneManager.SetActiveScene(scene);
    mat=new Material(Shader.Find("TrashEmpire/Daylight"));
    AssetDatabase.CreateAsset(mat,Dir+"Art/Materials/Daylight.mat");
    Part("Neighborhood",Streets);
    Part("Fountain Park",Park);

    Part("Collection",()=>Depot(-14,-5,teal));
    Part("Shop",()=>Depot(13,-7,red));
    Part("Garage",()=>Depot(19,-7,teal));
    Part("Processing",Conveyor);
    Part("Transport",Truck);
    var sun=Root("Afternoon").AddComponent<Light>();
    sun.type=LightType.Directional;sun.shadows=LightShadows.Soft;
    sun.transform.rotation=Quaternion.Euler(53,-32,0);
    var cam=Root("Main Camera").AddComponent<Camera>();
    cam.tag="MainCamera";cam.orthographic=true;cam.orthographicSize=14;
    cam.transform.rotation=Quaternion.Euler(43,-22,0);
    cam.transform.position=P(1,1,-1)-cam.transform.forward*42;
    cam.farClipPlane=95;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.cyan;
    Expand();
    AssetDatabase.SaveAssets();
    if(SceneManager.sceneCount==2&&!SceneManager.GetSceneAt(0).isDirty && SceneManager.GetSceneAt(0).path=="Assets/Scenes/SampleScene.unity")
        EditorSceneManager.CloseScene(SceneManager.GetSceneAt(0),true);
 }
}
}
#endif
