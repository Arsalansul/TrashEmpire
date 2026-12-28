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
 // Overlapping courses. The dark roof deck closes the joints, so tiles need no underside.
 void RoofTiles(float x,float z,int side,int roof,int trim){
    const int courses=4, columns=6;
    int edge=roof==red?0xff925e:0x53759c;
    int lip=roof==red?0xd9472a:0x243c59;
    const float step=.86f, span=.97f;
    for(int row=0;row<courses;row++)
    for(int col=0;col<columns;col++){
        float center=(row+.5f)*step;
        float depth=z+(col-2.5f)*span;
        int clay=(row+col*3)%5==0 ? (roof==red?0xe65632:0x30486a) : roof;
        Vector3 Corner(int u,int v,float inset,float lift){
            float run=center+side*u*(step*.5f-inset);
            return P(x+side*run,6.31f-.488f*run+side*u*.045f+lift,depth+v*(span*.5f-inset));
        }
        var a=Corner(-1,-1,.064f,.086f);
        var b=Corner(-1, 1,.064f,.086f);
        var c=Corner( 1, 1,.064f,.086f);
        var d=Corner( 1,-1,.064f,.086f);
        var e=Corner(-1,-1,.013f,.019f);
        var f=Corner(-1, 1,.013f,.019f);
        var g=Corner( 1, 1,.013f,.019f);
        var h=Corner( 1,-1,.013f,.019f);
        Face(clay,a,b,c,d);
        // Bake edge highlights and contact shade into the shared vertex colours.
        Face(side<0?edge:trim,e,f,b,a);
        Face(edge,f,g,c,b);
        Face(side>0?edge:trim,g,h,d,c);
        Face(lip,h,e,a,d);
        var drop=Vector3.down*.17f;
        if(side>0) Face(trim,g+drop,h+drop,h,g);
        else Face(trim,e+drop,f+drop,f,e);
    }
 }
 void House(float x,float z,int paint,int roof){
    B(paint,x,0,z,6,4.7f,5);Block(x,z,6,5,5);
    B(ivory,x,2.3f,z,6.1f,.19f,5.1f);
    B(0x125455,x,0,z-2.55f,1.2f,2.14f,.16f);
    for(int i=0;i<2;i++) B(0x238579,x,.24f+i*.94f,z-2.65f,.94f,.8f,.09f);
    B(ivory,x,0,z-2.85f,1.7f,.17f,.65f);
    B(gold,x+.36f,1,z-2.76f,.17f,.17f,.15f);
    int trim=roof==red?0xb93f2d:0x233956;
    int highlight=roof==red?0xff8350:0x456991;
    B(trim,x,2.12f,z-2.85f,1.84f,.15f,.85f);
    B(roof,x,2.27f,z-2.85f,1.9f,.12f,.9f);
    for(int j=-2;j<=2;j++){
        float mid=z+j*1.18f;
        foreach(int sign in new[]{-1,1})
            B(highlight,x+sign*.105f,6.35f,mid,.29f,.15f,1.15f,0,-sign*31);
    }
    foreach(int side in new[]{-1,1}){
        B(trim,x+side*1.65f,5.12f,z,3.98f,.3f,5.75f,0,-side*26);
        B(ivory,x+side*1.65f,5.29f,z-2.9f,3.98f,.17f,.13f,0,-side*26);
        RoofTiles(x,z,side,roof,trim);
        if(side<0 && roof==navy){
            B(trim,x-1.78f,5.45f,z-.4f,1.72f,.16f,2.25f,0,26);
            B(blue,x-1.81f,5.58f,z-.4f,1.44f,.09f,1.99f,0,26);
            B(ivory,x-1.84f,5.67f,z-.4f,1.5f,.06f,.1f,0,26);
        }
        for(int j=0;j<2;j++){
            float a=x+side*1.8f,b=.7f+j*2.35f;
            B(ivory,a,b,z-2.53f,1.5f,1.36f,.16f);
            B(0x326684,a,b+.13f,z-2.63f,1.24f,1.1f,.09f);
            B(ivory,a,b+1.25f,z-2.71f,1.67f,.16f,.35f);
            B(ivory,a,b+.7f,z-2.7f,1.32f,.09f,.07f);
            B(ivory,a,b,z-2.7f,.09f,1.28f,.07f);
            B(ivory,a,b,z-2.7f,1.7f,.13f,.42f);
            if(j==0){
                B(wood,a,b-.13f,z-2.89f,1.36f,.24f,.38f);
                B(leaf,a,b+.09f,z-2.89f,1.29f,.19f,.4f);
                for(int k=-1;k<=1;k++) B(k==0?gold:ivory,a+k*.42f,b+.26f,z-2.94f,.21f,.15f,.21f);
            }
        }
    }
    Face(paint,P(x-3,4.67f,z-2.5f),P(x,6.22f,z-2.5f),P(x+3,4.67f,z-2.5f));
    B(paint,x+2,4.7f,z+.8f,.77f,1.6f,.76f);
    B(ivory,x+2,6.3f,z+.8f,.94f,.23f,.95f);
    B(trim,x+2,6.53f,z+.8f,.56f,.03f,.57f);
 }
 void Truck(){
    // Recessed shutter with separate jambs and no overlapping backing plate.
    foreach(int side in new[]{-1,1}) B(ivory,8+side*1.19f,1.45f,-13.40f,.14f,1.95f,.21f);
    B(ivory,8,3.23f,-13.40f,2.24f,.17f,.21f);
    B(ink,8,1.45f,-13.36f,2.24f,1.78f,.1f);
    for(int i=0;i<5;i++)B(dark,8,1.48f+i*.35f,-13.44f,2.21f,.30f,.1f);
    B(dark,8,.6f,-10,3,.63f,6.6f);Block(8,-10,3,3,7);
    const int orange=0xed671b;
    Cap(orange,8,1.23f,-11,3.15f,2.49f,4.66f);
    RecycleMark(P(8,3.74f,-11),Quaternion.Euler(90,0,0),1.55f);
    B(navy,8,1.12f,-6.46f,3.16f,.3f,.23f);
    B(ink,8,1.44f,-6.49f,1.36f,.48f,.16f);
    for(int j=0;j<2;j++) B(steel,8,1.51f+j*.18f,-6.39f,1.24f,.07f,.1f);
    Cap(ivory,8,1.24f,-7.55f,3,2.12f,2);
    B(dark,8,2,-6.53f,2.72f,1.1f,.12f);
    B(gold,8,3.36f,-7.5f,.9f,.24f,.41f);
    foreach(int s in new[]{-1,1}){
        B(0xff9c29,8,1.25f,-11+s*2.09f,3.21f,2.51f,.16f);
        B(0xff9630,8+s*1.5f,3.65f,-11,.14f,.15f,4.22f);
        B(ink,8+s*1.58f,1.34f,-11,.11f,.21f,4.36f);
        B(red,8+s*1.18f,.89f,-13.38f,.44f,.24f,.12f);
        B(ink,8+s*1.65f,2.39f,-6.77f,.32f,.54f,.23f);
        RecycleMark(P(8+s*1.59f,2.57f,-11),Quaternion.Euler(0,-s*90,0),1.27f);
    }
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
