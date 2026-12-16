using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TrashEmpire {
public partial class DistrictBuilder {
    void Playground(){
        B(0xeca868,-32,0,9,13,.1f,11);
        C(0x4dbcc1,-32,.1f,9,5,.06f,5,24);
        for(int i=0;i<21;i++){
            float x=-38+i*.6f;
            B(i%2==0?gold:red,x,0,14,.45f,1.3f,.14f);
        }
        B(wood,-32,.5f,14,12.6f,.2f,.18f);
        Block(-32,14,12.6f,1.4f,.3f);
        foreach(int s in new[]{-1,1}){
            Tree(-32+s*6,12);
            Tree(-32+s*6,5);
            foreach(int t in new[]{-1,1})
                C(gold,-34+s,.16f,10+t,.13f,3.6f,.13f);
            B(gold,-34+s,1.05f,7.54f,3.8f,.24f,.18f,90,30);
        }
        B(red,-34,1.95f,10,2.4f,.26f,2.4f);
        C(red,-34,3.74f,10,2.14f,1.3f,.14f,4);
        B(blue,-34,.95f,7.54f,3.82f,.19f,1.96f,90,30);
        Block(-34,8.6f,2.4f,3.6f,5.3f);
        for(int i=0;i<6;i++)B(ivory,-34,.31f+i*.32f,11.2f,1.8f,.12f,.2f);
        for(int i=0;i<3;i++){
            B(teal,-31+i*2,.16f,11,.22f,3.4f,.26f);
            if(i==2)break;
            B(red,-30+i*2,.8f,11,1.25f,.19f,.69f);
            foreach(int s in new[]{-1,1})B(dark,-30+i*2+s*.54f,.9f,11,.055f,2.62f,.055f);
        }
        B(gold,-29,3.53f,11,4.55f,.24f,.38f);
        Block(-29,11,4.5f,3,.8f);
        C(red,-29,.15f,6,1.6f,.25f,1.6f);
        C(gold,-29,.4f,6,.22f,1,.22f);
        B(blue,-29,.66f,6,2.8f,.2f,.3f,23,15);
        Block(-29,6,3,1,2);
    }

    void Market(){
        B(0xe0c7aa,30,0,9,16,.11f,11);
        B(ivory,30,.11f,12,13,4.8f,6);
        Block(30,12,13,5,6);
        B(teal,30,4.7f,12,13.6f,.55f,6.6f);
        for(int i=-6;i<=6;i++){
            B(0x4484a2,30+i,.38f,8.94f,.91f,2.83f,.18f);
            B(blue,30+i,1.25f,8.81f,.91f,1.89f,.09f);
            B(i%2==0?red:ivory,30+i,3.2f,8.34f,1,.38f,1.76f);
            B(i%2==0?red:ivory,30+i,2.95f,7.48f,1,.44f,.16f);
        }
        B(red,30,3.88f,8.68f,5.6f,2.3f,.37f);
        B(ivory,30,4.61f,8.43f,2,.8f,.16f);
        foreach(int s in new[]{-1,1}){
            B(ivory,30+s*1.04f,5.32f,8.43f,.16f,.56f,.18f,0,s*24);
            B(dark,30+s*.69f,4.17f,8.43f,.32f,.32f,.18f);
            Tree(30+s*7,6);
            for(int i=0;i<3;i++){
                float x=30+s*(2.4f+1.45f*i);
                B(wood,x,.11f,6.57f,1.35f,.79f,1.21f);
                for(int j=0;j<3;j++)for(int k=0;k<3;k++)
                    Bush(x+j*.38f-.38f,.9f,6.17f+k*.38f,.22f,i==0?red:i==1?gold:leaf);
            }
            Block(30+s*3.85f,6.57f,4.4f,1,1.2f);
        }
    }

    void Yard(){
        B(0x958e8c,0,-.14f,-22,48,.18f,8);
        for(int x=-20;x<=20;x+=8){
            foreach(int s in new[]{-1,1}){
                B(gold,x+s*3.44f,.04f,-22,.13f,.03f,6);
                B(gold,x,.04f,-22+s*3,7,.03f,.13f);
            }
        }
        for(int i=-4;i<=4;i++){
            B(i%2==0?teal:red,i*5,-.05f,-27.6f,4.9f,2.3f,2.6f);
            for(int j=-4;j<=4;j++)B(dark,i*5+j*.5f,.09f,-26.29f,.06f,2,.09f);
        }
        for(int i=-4;i<=4;i++){
            Tree(-40,i*5);Tree(40,i*5);
        }
        for(int i=-7;i<=7;i++)Tree(i*5,19,1.35f);
        foreach(int x in new[]{-32,30})
            for(int j=-3;j<=3;j++)B(ivory,x,.01f,1+j*.58f,2.7f,.02f,.33f);
    }
    void Bottle(int c){
        C(c,0,0,0,.17f,.43f,.17f,7);
        C(ivory,0,.12f,0,.18f,.16f,.18f,7);
        C(c,0,.43f,0,.17f,.12f,.079f,7);
        C(red,0,.55f,0,.084f,.1f,.084f,7);
    }
    Transform[] Scatter(string name,System.Action draw,Vector3[] points){
        var parent=Root(name+" pickups");
        Part(name,draw);
        var model=group;
        var result=new Transform[points.Length];
        for(int i=0;i<points.Length;i++){
            var item=i==0?model:Object.Instantiate(model);
            item.name=name+" "+(i+1);
            item.transform.SetParent(parent.transform);
            item.transform.position=points[i];
            item.transform.rotation=Quaternion.Euler(0,i*73,0);
            result[i]=item.transform;
        }
        return result;
    }
    [MenuItem("Trash Empire/Expand City")]
    static void Upgrade(){
        var current=SceneManager.GetActiveScene();
        if(current.path!=Dir+"Scenes/City.unity" || current.isDirty || current.GetRootGameObjects().Any(g=>g.GetComponent<CityShift>()))return;
        new DistrictBuilder{scene=current,mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Art/Materials/Daylight.mat")}.Expand();
    }
    void Expand(){
        GameObject Find(string key)=>scene.GetRootGameObjects().First(g=>g.name==key);
        var old=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="Street Waste");
        if(old)Object.DestroyImmediate(old);
        Part("Playground",Playground);
        Part("Supermarket",Market);
        Part("Industrial reserve",Yard);
        var game=Root("City Shift").AddComponent<CityShift>();
        game.line=Find("Processing");
        game.park=Find("Fountain Park");
        Part("Park works",()=>{
            B(0xc4996b,9,.08f,10,13,.04f,11);
            for(int i=0;i<=12;i++){
                B(i%2==0?gold:dark,3+i,.51f,5,1,.46f,.14f);
                if(i%2==0)B(wood,3+i,.08f,5,.17f,1.34f,.18f);
                Bush(3+i,.12f,8+i%4,.9f,dark);
            }
            Block(9,10,13,1.5f,10);
        });
        game.barrier=group;
        group.SetActive(false);
        Part("Collector",()=>Person(0xff7615));
        game.worker=group.transform;
        game.worker.position=P(-4,.09f,3);
        var motor=group.AddComponent<CharacterController>();
        motor.center=Vector3.up;motor.height=2;motor.radius=.36f;
        Part("Assistant",()=>Person(teal));
        game.helper=group.transform;
        game.helper.position=P(-9,.09f,-3);
        game.sale=P(-10,0,-3);
        game.backpack=P(-6,0,-3);
        game.crusher=P(-8,0,-8);
        game.hire=P(-2,0,-4);
        game.gate=P(9,0,4);
        Part("Purchase pads",()=>{
            foreach(var p in new[]{game.backpack,game.crusher,game.hire}){
                C(ivory,p.x,.052f,p.z,1.36f,.03f,1.36f);
                C(leaf,p.x,.082f,p.z,1.23f,.03f,1.23f);
                B(ivory,p.x,.112f,p.z,.27f,.02f,1.27f);
                B(ivory,p.x,.112f,p.z,1.27f,.02f,.27f);
            }
        });
        var points=new Vector3[40];
        for(int i=0;i<points.Length;i++)
            points[i]=P(-2-i/5*2.66f-(i%5)*.42f,.09f,4.66f+.66f*Mathf.Sin(i*4.5f)+i%2*.74f);
        game.plastic=Scatter("Plastic",()=>Bottle(blue),points);
        Scatter("Cardboard",()=>{
            B(0xbf783c,0,0,0,.76f,.57f,.68f);
            B(0xffd184,0,0,0,.17f,.58f,.69f);
        },new[]{P(-30,.17f,8),P(-31,.17f,7),P(-34,.17f,5),P(25,.12f,5),P(26,.12f,4),P(34,.12f,5)});
        Scatter("Glass",()=>Bottle(0x20895b),new[]{P(28,.12f,5),P(29,.12f,4),P(34,.12f,4),P(35,.12f,5),P(33,.12f,5)});
        DressCity(game);
        var camera=Find("Main Camera").GetComponent<Camera>();
        camera.orthographicSize=28;
        camera.backgroundColor=new Color32(160,215,81,255);
        camera.transform.rotation=Quaternion.Euler(49,-9,0);
        camera.transform.position=P(0,1,-3)-camera.transform.forward*48;
        EditorSceneManager.SaveScene(scene,Dir+"Scenes/City.unity");
        AssetDatabase.SaveAssets();
    }
}
}
