using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System;

namespace TrashEmpire {
public partial class DistrictBuilder {
 const string LoopDir=Dir+"Art/Meshes/Districts/";
 const int lawn=0x95d64a, paving=0xf4c39a, asphalt=0x606475, navy=0x304d73;
 Transform district;
 CityShift shift;

 [MenuItem("Trash Empire/Rebuild City 0.2")]
 static void Rebuild(){
    var old=SceneManager.GetActiveScene();
    if(old.isDirty || Application.isPlaying || SceneManager.sceneCount!=1 || old.path!=Dir+"Scenes/City.unity")
        throw new InvalidOperationException("Open the saved City scene alone first");

    if(EditorUtility.DisplayDialog("City 0.2","Replace City and generated meshes? Manual changes will be lost.","Rebuild","Cancel"))
        new DistrictBuilder().Generate(old);
 }
 void Generate(Scene old){
    scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
    SceneManager.SetActiveScene(scene);
    mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Art/Materials/Daylight.mat");
    if(!AssetDatabase.IsValidFolder(LoopDir.TrimEnd('/')))AssetDatabase.CreateFolder(Dir+"Art/Meshes","Districts");
    shift=Root("City Shift").AddComponent<CityShift>();
    district=Root("01 Residential loop").transform;
    Residential();GroundDetails();
    district=Root("02 Market square").transform;
    district.position=P(0,0,44);
    MarketSquare();CommerceDetails();
    district=Root("03 Industrial estate").transform;
    district.position=P(52,0,44);
    Industrial();PlantDetails();
    district=Root("04 Airport").transform;
    district.position=P(52,0,0);
    Airport();Apron();
    district=Root("Green belt").transform;
    Link();
    var sun=Root("Afternoon").AddComponent<Light>();
    sun.type=LightType.Directional;sun.shadows=LightShadows.Soft;
    sun.transform.rotation=Quaternion.Euler(54,-33,0);
    var cam=Root("Main Camera").AddComponent<Camera>();
    cam.tag="MainCamera";cam.orthographic=true;cam.orthographicSize=15.3f;
    cam.transform.rotation=Quaternion.Euler(47,0,0);
    cam.transform.position=P(0,1,0)-cam.transform.forward*34;
    cam.farClipPlane=150;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color32(130,196,69,255);
    string path=old.path;
    EditorSceneManager.CloseScene(old,true);
    if(!EditorSceneManager.SaveScene(scene,path))throw new InvalidOperationException(path);
    AssetDatabase.SaveAssets();
 }
 GameObject Obj(string label,float x=0,float z=0){
    var go=Root(label);
    go.transform.SetParent(district,false);go.transform.localPosition=P(x,0,z);
    return go;
 }
 void Render(GameObject go,Mesh mesh){
    go.AddComponent<MeshFilter>().sharedMesh=mesh;
    go.AddComponent<MeshRenderer>().sharedMaterial=mat;
 }
 GameObject Model(string name,float x,float z,float scale=1,float yaw=0){
    var go=Obj(name,x,z);
    Render(go,AssetDatabase.LoadAssetAtPath<Mesh>(Dir+"Art/Meshes/City/"+name+".asset"));
    go.transform.localScale=Vector3.one*scale;
    go.transform.localRotation=Quaternion.Euler(0,yaw,0);
    return go;
 }
 GameObject Bake(string label,Action draw,float x=0,float z=0){
    group=Obj(label,x,z);draw();
    string path=LoopDir+label+".asset";
    var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
    if(!mesh)mesh=new Mesh{name=label};
    mesh.Clear();
    if(v.Count>65000)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
    mesh.SetVertices(v);mesh.SetColors(colors);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
    if(!AssetDatabase.Contains(mesh))AssetDatabase.CreateAsset(mesh,path);
    else EditorUtility.SetDirty(mesh);
    Render(group,mesh);
    v.Clear();indices.Clear();colors.Clear();
    return group;
 }
 void Slab(int c,float x,float z,float w,float d,float y=.05f,float yaw=0)=>B(c,x,y-.04f,z,w,.04f,d,yaw);
 void Ring(float w,float h,float radius,float width){
    // Rounded corners use the same sample points for pavement, curb and lane.
    var points=new System.Collections.Generic.List<Vector3>();
    var normals=new System.Collections.Generic.List<Vector3>();
    for(int side=0;side<4;side++){
        var center=P((side<2?1:-1)*(w-radius),0,(side==0||side==3?1:-1)*(h-radius));
        for(int i=0;i<=10;i++){
            var n=Quaternion.Euler(0,side*90+i*9,0)*Vector3.forward;
            points.Add(center+n*radius);normals.Add(n);
        }
    }
    for(int i=0;i<points.Count;i++){
        int j=(i+1)%points.Count;
        void Strip(int color,float span,float y){
            var a=points[i]+Vector3.up*y;var b=points[j]+Vector3.up*y;
            Face(color,a+normals[i]*span,b+normals[j]*span,b-normals[j]*span,a-normals[i]*span);
        }
        Strip(paving,width+1.27f,.041f);
        Strip(ivory,width+.15f,.055f);
        Strip(asphalt,width,.065f);
        var delta=points[j]-points[i];
        float angle=-Mathf.Atan2(delta.z,delta.x)*Mathf.Rad2Deg;
        int count=Mathf.Max(1,Mathf.RoundToInt(delta.magnitude/1.65f));
        if(i%11<10 && i%2==0)continue;
        for(int k=0;k<count;k++){
            var p=points[i]+delta*((k+.5f)/count);
            if(Mathf.Min(Mathf.Abs(p.x),Mathf.Abs(p.z))>1.45f)Slab(ivory,p.x,p.z,.82f,.093f,.078f,angle);
        }
    }
    foreach(int s in new[]{-1,1})for(int j=-3;j<=3;j++){
        Slab(ivory,j*.36f,s*h,.22f,width*1.87f,.084f);
        Slab(ivory,s*w,j*.36f,width*1.87f,.22f,.084f);
    }
 }
 void Lamp(float x,float z){
    C(navy,x,0,z,.18f,.51f,.11f,6);
    C(navy,x,.51f,z,.085f,1.94f,.064f,6);
    C(0xffebad,x,2.45f,z,.16f,.43f,.24f,6);
    C(navy,x,2.88f,z,.32f,.28f,.045f,6);
 }
 void Flowers(float x,float z){
    B(ivory,x,0,z,2,.32f,1.04f);
    for(int i=-1;i<=1;i++){
        Bush(x+i*.58f,.29f,z,.5f,leaf);
        Bush(x+i*.58f,.91f,z-.18f,.14f,i==0?gold:ivory);
    }
    Block(x,z,2,.8f,1);
 }
 void Fence(float x,float z,int count,bool vertical=false){
    float length=count*.38f;
    for(int i=0;i<count;i++){
        float t=(i-(count-1)*.5f)*.38f;
        float a=x+(vertical?0:t),b=z+(vertical?t:0);
        B(ivory,a,.08f,b,.2f,.71f,.18f);
        C(ivory,a,.79f,b,.145f,.17f,.02f,4);
    }
    B(ivory,x,.46f,z,vertical?.11f:length,.13f,vertical?length:.11f);
    Block(x,z,vertical?.18f:length,1,vertical?length:.18f);
 }
 void ParkLoop(){
    Slab(lawn,0,0,17.4f,8.6f,.088f);
    Slab(0xffdb9f,0,0,16.1f,1.42f,.098f);
    Slab(0xffdb9f,0,0,1.9f,8.61f,.099f);
    C(paving,0,.101f,0,2.48f,.025f,2.48f,20);
    C(ivory,0,.13f,0,1.64f,.3f,1.66f,20);
    C(leaf,0,.43f,0,1.51f,.24f,1.52f,20);
    Block(0,0,2.7f,.8f,2.7f);
    for(int i=0;i<12;i++){
        var f=Quaternion.Euler(0,i*30,0)*Vector3.forward*1.08f;
        Bush(f.x,.65f,f.z,.22f,i%2==0?gold:ivory);
    }
    Bush(0,.65f,0,.68f,leaf);
    foreach(int s in new[]{-1,1}){
        Fence(5*s,-4.21f,18);Fence(5*s,4.21f,18);
        Fence(8.49f*s,0,22,true);
        Lamp(5*s,-3.56f);Lamp(5*s,3.56f);
        foreach(int t in new[]{-1,1}){
            Tree(6.88f*s,2.43f*t,.92f);
            float x=s*3.3f,z=t*2.22f;
            for(int i=-1;i<=1;i++)B(wood,x,.51f,z+i*.22f,2.12f,.12f,.19f);
            B(wood,x,.85f,z+t*.34f,2.12f,.37f,.12f);
            foreach(int k in new[]{-1,1})B(dark,x+k*.77f,.1f,z,.12f,.45f,.66f);
            Block(x,z,2.12f,1,.78f);
        }
    }
 }

 void Residential(){
    Bake("Ring street",()=>{
        Slab(paving,0,0,42,35,.025f);
        Block(0,0,43,.08f,36);group.GetComponent<BoxCollider>().center=P(0,-.04f,0);
        Ring(12,7,4,1.52f);
        for(int j=-10;j<=10;j++)for(int k=-8;k<=-5;k++)
            Slab((j+k)%3==0?0xffd1aa:0xfaca9c,2*j,2*k-.5f,1.97f,1.97f,.043f);
        foreach(int s in new[]{-1,1}){
            Lamp(14.5f*s,1.7f);Lamp(14.5f*s,-2.1f);
            Lamp(8.6f*s,-10); Lamp(8.6f*s,-16);
            Flowers(6*s,-10.2f);Flowers(6*s,-16.22f);
            Slab(lawn,8.9f*s,14,13.7f,7.5f);
            Fence(6.8f*s,10.42f,12);
            Lamp(2.1f*s,10.45f);
            for(int i=0;i<3;i++)Slab(ivory,3.15f*s,11+i*.68f,1.45f,.61f,.09f);
        }
    });
    Bake("North cottages",()=>{
        foreach(int s in new[]{-1,1}){
            House(5.19f*s,14.75f,s<0?0xffaf81:0xffdc93,s<0?red:navy);
            House(12.4f*s,14.75f,s<0?0xffdf94:0x9edac8,s<0?navy:red);
            Tree(8.78f*s,12.46f);
            Flowers(10.6f*s,10.78f);
            Tree(s*15.7f,9.33f);
            for(int i=0;i<4;i++)Bush((2.4f+i*.53f)*s,.05f,10.86f,.45f,leaf);
        }
    });
    foreach(int s in new[]{-1,1}){
        var wing=Bake(s<0?"West villas":"East villas",()=>{
            House(0,0,s<0?0x95cae2:0xffde91,s<0?navy:red);
            House(-7*s,0,0xffcd98,s<0?red:navy);
            Tree(-3.5f*s,-2.1f);
        },18.43f*s,3.24f);
        wing.transform.localRotation=Quaternion.Euler(0,s*90,0);
    }
    Bake("Garden",ParkLoop);
    shift.park=Bake("Open gates",()=>{
        foreach(int s in new[]{-1,1})Fence(s*1.52f,-3.42f,4,true);
    });
    shift.barrier=Bake("Locked gates",()=>{
        foreach(int t in new[]{-1,1}){
            for(int j=-6;j<=6;j++)B(navy,j*.226f,.09f,t*4.22f,.084f,1.65f-.07f*Mathf.Abs(j),.12f);
            B(navy,0,.7f,t*4.22f,3,.17f,.14f);
            Block(0,t*4.22f,3.2f,2,.2f);
            foreach(int s in new[]{-1,1}){
                B(0xffdb93,s*1.55f,0,t*4.22f,.48f,1.58f,.48f);
                Bush(s*1.55f,1.58f,t*4.22f,.26f,ivory);
            }
        }
        Barrier(-1.27f,16,6);
        B(gold,0,.64f,-4.38f,.79f,.68f,.24f);
        B(dark,0,.85f,-4.52f,.14f,.23f,.05f);
    });
    shift.park.SetActive(false);
    Bake("Corner services",()=>{
        foreach(int s in new[]{-1,1}){
            float x=16,z=s<0?-12:-5.78f;
            B(s<0?0xffdda2:0x649cd2,x,0,z,5.3f,3.12f,4.21f);
            Block(x,z,5.3f,3.1f,4.21f);
            B(s<0?red:navy,x,3.12f,z,5.75f,.46f,4.65f);
            B(dark,x,.13f,z-2.12f,4.27f,2.3f,.18f);
            for(int i=-4;i<=4;i++){
                if(s<0)B(i%2==0?teal:ivory,x+i*.6f,2.36f,z-2.59f,.6f,.29f,1.19f);
                else B(0xced7e3,x,1.24f+i*.24f,z-2.25f,3.93f,.217f,.16f);
            }
            if(s<0)for(int i=-1;i<=1;i++){
                B(blue,x+i*1.3f,.22f,z-2.26f,1.14f,1.91f,.14f);
                B(gold,x+i*1.3f,.88f,z-2.35f,.84f,.2f,.08f);
            }
            else for(int i=-1;i<=1;i++)B(blue,x+i*1.35f,3.58f,z,.9f,.14f,2.2f);
        }
        Flowers(12.2f,-14.11f);Fence(16.2f,-16.36f,16);
        B(teal,0,0,-10.34f,4.12f,2.1f,2.15f);Block(0,-10.34f,4.1f,2,2.15f);
        B(gold,0,2.08f,-10.34f,4.58f,.36f,2.63f);
        B(dark,0,.64f,-11.46f,2.66f,.94f,.18f);
        B(gold,0,.55f,-11.64f,3.1f,.18f,.55f);
        B(leaf,0,2.36f,-10.38f,2.25f,.99f,.32f);
        for(int i=0;i<3;i++){
            float a=i*120*Mathf.Deg2Rad;
            B(ivory,.3f*Mathf.Sin(a),2.78f+.26f*Mathf.Cos(a),-10.56f,.61f,.16f,.09f,0,-120*i);
        }
    });
    shift.sale=P(0,0,-12.44f);shift.backpack=P(4.4f,0,-12.35f);
    shift.crusher=P(-10,0,-12);shift.hire=P(-5.9f,0,-12.5f);shift.gate=P(0,0,-5);
    Bake("Build pads",()=>{
        foreach(var p in new[]{shift.backpack,shift.crusher,shift.hire}){
            Slab(ivory,p.x,p.z,2.52f,2.18f,.09f);
            Slab(0x80d633,p.x,p.z,2.29f,1.98f,.11f);
            Slab(ivory,p.x,p.z,1.23f,.27f,.13f);Slab(ivory,p.x,p.z,.27f,1.23f,.13f);
        }
        Slab(0xb09188,-15,-11,7.7f,10,.08f);
        for(int i=0;i<7;i++){
            B(dark,-18.8f,0,-6.75f-1.51f*i,.13f,.86f,.13f);
            B(gold,-18.8f,.61f,-6.75f-1.51f*i,.13f,.14f,1.52f);
        }
    });
    Bake("Plant shell",()=>{
        B(teal,-15,0,-8,6,4.1f,4);Block(-15,-8,6,4,4);
        B(gold,-15,4.06f,-8,6.58f,.51f,4.62f);
        B(dark,-15,0,-10.03f,3.43f,2.54f,.28f);
        foreach(int s in new[]{-1,1})B(gold,-15+s*1.81f,0,-10.18f,.24f,2.67f,.25f);
        for(int i=0;i<2;i++){
            C(ivory,-17+i*1.34f,4.55f,-7,.48f,1.26f,.39f);
            C(dark,-17+i*1.34f,5.81f,-7,.34f,.02f,.34f);
            B(blue,-14+i*1.15f,4.57f,-8,.85f,.13f,2);
        }
    });
    shift.line=Bake("Recycling kiosk",()=>{
        B(navy,-15,.34f,-12,2.62f,.5f,4);
        Block(-15,-12,2.6f,1,4);
        for(int j=0;j<9;j++)B(0x7d91a3,-15,.84f,-10.4f-j*.41f,2.31f,.11f,.34f);
        for(int j=0;j<4;j++)Bush(-15,.95f,-11-j*.7f,.39f,gold);
    });
    shift.worker=Model("Collector",0,-16).transform;
    shift.worker.position+=Vector3.up*.09f;
    var motor=shift.worker.gameObject.AddComponent<CharacterController>();motor.radius=.36f;motor.height=2;motor.center=Vector3.up;
    shift.helper=Model("Assistant",-5,-12).transform;
    shift.helper.position+=Vector3.up*.09f;
    WasteLoop();
 }

 void WasteLoop(){
    shift.plastic=new Transform[40];
    shift.supplies=new Transform[4];
    shift.piles=new GameObject[5];
    int n=0;
    void BottleAt(float x,float z,Transform parent){
        var item=Model("Plastic",x,z).transform;
        item.name="Plastic "+(++n);item.localPosition+=Vector3.up*.096f;
        item.SetParent(parent,true);shift.plastic[n-1]=item;
    }
    var first=Obj("First five");
    for(int j=-2;j<=2;j++)BottleAt(.68f*j,-14+.07f*j*j,first.transform);
    var spots=new[]{P(-4,0,-14.75f),P(4,0,-14.75f),P(-14.6f,0,2.43f),P(-3,0,9.41f),P(14.58f,0,3.4f)};
    for(int i=0;i<5;i++){
        var pos=spots[i];
        var pile=Model("Discarded bags",pos.x,pos.z);
        shift.piles[i]=pile;
        int size=new[]{5,5,8,9,8}[i];
        for(int j=0;j<size;j++){
            float a=(j%5-2)*.62f,r=.86f+(j/5)*.44f;
            BottleAt(pos.x+r*Mathf.Sin(a),pos.z+.26f-r*Mathf.Cos(a),pile.transform);
        }
    }
    Bake("Supply bins",()=>{
        for(int i=0;i<4;i++){
            float x=i%2==0?-9.8f:9.8f,z=i<2?-9.47f:9.43f;
            B(0x137962,x,.1f,z,1.92f,1.12f,1.03f);
            B(teal,x,1.17f,z,2,.16f,1.13f);
            B(dark,x,1.33f,z,1.81f,.04f,.94f);
            B(ivory,x,.46f,z-.53f,.27f,.51f,.04f);
            Block(x,z,1.94f,1.4f,1.05f);
            shift.supplies[i]=Obj("Supply "+i,x,z).transform;
            shift.supplies[i].localPosition+=Vector3.up*1.36f;
        }
    });
 }
 void Link(){
    Bake("Canal",()=>{
        Slab(lawn,26,22,170,140,-.06f);
        for(int i=0;i<40;i++){
            float z=-17+i*2;
            if(Mathf.Abs(z)<3||Mathf.Abs(z-44)<3||Mathf.Abs(z-22)<6)continue;
            foreach(int s in new[]{-1,1}){
                Bush(26+s*2.8f,0,z,.83f,leaf);
                Bush(26+s*2.49f,0,z+.89f,.71f,0x657688);
            }
        }
        Slab(0x36bcea,26,22,5.4f,116,-.03f);
        for(int j=0;j<3;j++){
            float z=j*22;
            Slab(paving,26,z,j==1?43:12,5,.035f);
            foreach(int s in new[]{-1,1})B(ivory,26,.07f,z+s*2.5f,12,.47f,.25f);
        }
        C(asphalt,26,.05f,22,6,.05f,6,32);
        C(ivory,26,.1f,22,3.36f,.14f,3.36f,32);
        C(leaf,26,.24f,22,3.13f,.14f,3.13f,32);
        for(int j=0;j<12;j++){
            var p=Quaternion.Euler(0,j*30,0)*Vector3.forward*2.17f;
            Bush(26+p.x,.38f,22+p.z,.51f,j%2==0?ivory:gold);
        }
        Tree(26,22,1.4f);
        foreach(int x in new[]{0,52}){
            Slab(paving,x,22,6,11,.02f);
            Slab(asphalt,x,22,4,11,.03f);
            for(int i=0;i<6;i++)Slab(ivory,x,17.8f+i*1.7f,.11f,.81f,.05f);
        }
    });
    for(int row=0;row<2;row++){

        Bake("Orchard "+row+"0",()=>{
            foreach(int s in new[]{-1,1}){
                for(int i=-8;i<=8;i++){
                    if(Math.Abs(i)>1  || (row==1 && s>0))
                        Tree(i*2.58f,s*(19.8f+.52f*Mathf.Sin(i*7)),.8f+.21f*Mathf.Cos(i*3));
                }
                for(int i=-6;i<=6;i++)if(Math.Abs(i)>1)
                    Tree(s*21.95f,i*2.7f,1.06f);
            }
        },0,44*row);
        var twin=UnityEngine.Object.Instantiate(group,district);
        twin.transform.localPosition+=Vector3.right*52;
    }
 }
 void MarketSquare(){
    Bake("Market lanes",()=>{
        Slab(paving,0,0,42,35,.02f);Ring(12,5,4,1.65f);
        Slab(asphalt,0,-.8f,19,4.7f,.074f);
        for(int i=-5;i<=5;i++)Slab(ivory,i*1.78f,-.7f,.1f,4,.086f,13);
        foreach(int s in new[]{-1,1}){
            for(int i=0;i<3;i++)Flowers(s*(3+i*2.1f),-3.34f);
            Lamp(9*s,-3);Lamp(s*9,1);
        }
        for(int i=-3;i<=3;i++)Slab(ivory,i*.4f,3,.22f,3.35f,.09f);
        B(blue,0,2,-2,3.3f,.23f,2.5f);
        foreach(int s in new[]{-1,1})B(navy,1.48f*s,0,-2,.1f,2.1f,2.4f);
        for(int i=-1;i<=1;i++){
            B(0xaebbc8,i,.38f,-2,.78f,.55f,1.5f);B(red,i,.97f,-2.75f,.86f,.12f,.1f);
        }
    });
    Bake("Supermarket facade",()=>{
        B(ivory,1,0,11,25,5.8f,8);Block(1,11,25,6,8);
        B(red,1,5.1f,11,25.6f,.82f,8.4f);
        Slab(navy,1,11,24.7f,7.4f,5.96f);
        for(int i=-8;i<=5;i++){
            B(blue,i*1.22f,.36f,6.97f,1.13f,3.19f,.14f);
            B(i%2==0?red:ivory,i*1.22f,3.46f,6.43f,1.22f,.57f,1.24f);
        }
        B(red,0,4.18f,6.6f,5.2f,2.85f,.45f);
        B(ivory,0,5.15f,6.32f,2.4f,.99f,.15f);
        foreach(int s in new[]{-1,1}){
            B(ivory,s*.77f,4.64f,6.31f,.34f,.3f,.18f);
            B(gold,10+s*1.57f,0,6.81f,2.92f,3.94f,.21f);
            B(dark,10+s*1.57f,0,6.65f,2.55f,3.51f,.22f);
            Flowers(s*4.9f,5.88f);
        }
        B(navy,-16,4.1f,5,6,.36f,14);
        for(int i=0;i<4;i++){
            B(gold,-18,0,i*3-1,.21f,4.1f,.24f);
            B(gold,-14,0,i*3-1,.21f,4.1f,.24f);
            for(int j=0;j<3;j++)B(0xbb7942,-16,j*1.1f,i*3,2.54f,1.04f,2.18f);
        }
        Block(-16,4,4.5f,4,13);
    });
    Bake("Cardboard press",()=>Machine(-1),-12,0);
    for(int j=0;j<16;j++)Model("Cardboard",-7+j%8*2,-10-j%3,1.36f,j*47);
    Bake("Delivery van",Truck,7,9);
 }

 void Industrial(){
    Bake("Sorting works",()=>{
        Slab(0x989399,0,0,42,35,.035f);
        Ring(14,9,4,1.8f);
        for(int i=-1;i<=1;i++){
            int x=i*7;
            B(0xce6444,x,0,10,6.97f,6.6f,8);
            foreach(int s in new[]{-1,1})B(navy,x+s*1.78f,7.13f,10,4.1f,.32f,8.5f,0,-s*24);
            Face(0xce6444,P(x-3.5f,6.6f,6),P(x,8.25f,6),P(x+3.5f,6.6f,6));
            B(navy,x,.04f,5.96f,4.7f,3.53f,.27f);
            for(int k=-2;k<=2;k++)B(blue,x+k*1.2f,4.1f,5.94f,1.1f,1.39f,.24f);
            Block(x,10,7,7,8);
            int color=i<0?blue:i==0?gold:leaf;
            B(navy,x,.38f,-2,2.4f,.62f,10);
            for(int j=0;j<13;j++){
                B(0x77879a,x,1,-6.47f+j*.75f,2.16f,.09f,.68f);
                if(j%2==0)Bush(x,1.1f,-6.47f+j*.75f,.44f,color);
            }
            B(color,x,0,-7,3.4f,1.67f,2.24f);
            B(dark,x,1.67f,-7,3,.05f,1.9f);
            for(int j=0;j<5;j++)Bush(x-1.18f+j*.56f,1.71f,-7,.39f,color);
            Block(x,-2,2.5f,1.2f,10);
            for(int j=-1;j<=1;j++)B(gold,x+j*2.31f,.08f,-2,.13f,.01f,10);
        }
        for(int j=0;j<2;j++){
            for(int k=0;k<7;k++)C(k%2==0?red:ivory,12+j*3,k*1.58f,11,1,1.58f,1,12);
            B(gold,-19+j*7,0,1,.56f,6,.67f);
        }
        B(gold,-15.5f,6,1,9,.87f,.88f);
        C(dark,-15.5f,3,1,.11f,3,.11f);
        Bush(-15.5f,2,1,1,dark);
        foreach(int s in new[]{-1,1})B(dark,-15.5f+s*.97f,1.56f,1,.34f,1.8f,.5f,0,s*33);
    });
    Bake("Hauler",Truck,8,4);
    for(int i=0;i<6;i++)Model("Glass",3.5f+i*.45f,-12);
 }
 void Airport(){
    Bake("Terminal",()=>{
        Slab(0xa4a4a7,0,0,42,35,.023f);
        Slab(asphalt,17,0,5.6f,34,.044f);
        for(int i=-7;i<=7;i++)Slab(ivory,17,i*2,.18f,1,.061f);
        for(int i=-1;i<=1;i++){
            int x=i*8;
            B(ivory,x,0,12,7.82f,4.7f,7);
            B(navy,x,0,8.43f,6.8f,4.23f,.2f);
            B(0x2975c5,x,4.6f,12,7.83f,.73f,7.33f);
            foreach(int s in new[]{-1,1})B(gold,x+3.37f*s,0,8.27f,.18f,4.39f,.18f);
            Block(x,12,8,5,7);
        }
        B(ivory,-16,0,4,6,4,13);
        for(int j=0;j<6;j++)B(blue,-12.94f,.91f,-1+j*1.93f,.14f,2.78f,1.8f);
        C(ivory,-16,4,6,1.31f,5,.88f);
        C(navy,-16,9,6,1.31f,.57f,2.04f);
        C(blue,-16,9.57f,6,2.04f,1.61f,2.28f);
        C(navy,-16,11.18f,6,2.38f,.51f,2.38f);
        C(ivory,-16,11.69f,6,.09f,2,.09f);
        for(int i=-4;i<=4;i++){
            C(red,i*2,.05f,-9,.32f,.92f,.09f);
            C(ivory,i*2,.45f,-9,.23f,.17f,.19f);
            Slab(gold,i*2,-10,1.4f,.14f,.063f);
        }
    });
    var plane=Obj("Airliner",0,-1);
    plane.transform.localRotation=Quaternion.Euler(0,-18,0);
    for(int i=-3;i<=3;i++){
        int section=i;
        var body=Bake("Fuselage "+(i+4),()=>{
            float x=section*3;
            float r=section==-3?.64f:1.68f;
            C(ivory,x-1.5f,3,0,r,3,section==3?.53f:1.68f,16,true);
            if(Math.Abs(section)<3){
                for(int j=-1;j<=1;j++)B(navy,x+j*.82f,3.18f,-1.649f,.44f,.46f,.085f);
                B(blue,x,2.34f,-1.6f,3,.26f,.08f);
            }
            if(section==-3){
                C(ivory,-11,3,0,.21f,.5f,.64f,16,true);
                B(navy,-9.06f,3.24f,-1.15f,1.8f,.51f,.14f,19);
            }
            if(section==3){
                B(0x185ab4,9.12f,3.47f,0,2.54f,4.5f,.48f,0,-21);
                B(ivory,9.45f,5.65f,0,2.71f,.42f,.51f,0,14);
                B(ivory,8.81f,3,0,2.2f,.23f,7);
            }
        });
        body.transform.SetParent(plane.transform,false);
    }
    foreach(int s in new[]{-1,1}){
        var wing=Bake(s<0?"Port wing":"Starboard wing",()=>{
            B(ivory,1.3f,2.44f,4.34f*s,3.1f,.28f,8.6f,19*s);
            C(ivory,-2,1.78f,4.64f*s,1,2.83f,.82f,14,true);
            C(navy,-2.04f,1.78f,4.64f*s,.81f,.14f,.81f,14,true);
            B(gold,2,0,1.94f*s,.51f,2.45f,.48f);
            C(dark,2,.62f,1.94f*s,.62f,.46f,.62f,10,true);
        });
        wing.transform.SetParent(plane.transform,false);
    }
    Bake("Airport service",Truck,4,2);
 }
}
}
