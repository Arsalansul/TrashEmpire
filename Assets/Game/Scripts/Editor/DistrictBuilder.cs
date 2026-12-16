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
}
}
#endif
