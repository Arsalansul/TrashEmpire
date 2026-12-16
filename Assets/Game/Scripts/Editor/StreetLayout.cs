using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TrashEmpire
{
public partial class DistrictBuilder
{
    bool refreshLayout;

    [MenuItem("Trash Empire/Apply street layout")]
    static void ApplyLayout()
    {
        var current=SceneManager.GetActiveScene();
        var game=Object.FindFirstObjectByType<CityShift>();
        if(Application.isPlaying || current.isDirty || current.path!=Dir+"Scenes/City.unity"
           || SceneManager.sceneCount!=1 || !game || game.supplies is {Length: >0}) return;
        var builder=new DistrictBuilder{
            scene=current, refreshLayout=true,
            mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Art/Materials/Daylight.mat")
        };
        builder.Part("Neighborhood",builder.Streets);
        builder.Part("Collection",()=>builder.Depot(-14,-5,teal));
        builder.Part("Processing",builder.Conveyor);
        builder.DressCity(game);
        EditorSceneManager.SaveScene(current);
        AssetDatabase.SaveAssets();
    }

    void DressCity(CityShift game)
    {
        game.sale=P(-10,0,-3);
        var works=Root("Recycling plant");
        game.line.transform.SetParent(works.transform);
        Part("Bottle crusher",()=>Machine(-8));
        group.transform.SetParent(works.transform);
        Part("Block press",()=>Machine(-1));
        group.transform.SetParent(works.transform);
        game.line=works;

        Part("Gardens",Gardens);
        Part("Cafe",Cafe);
        group.transform.SetParent(game.park.transform);
        Part("Loading dock",LoadingDock);
        Part("Buyback booth",Buyback);
        Part("Footpaths",Paths);
        Part("Collection bins",Bins);
        game.supplies=new Transform[4];
        for(int i=0;i<4;i++){
            var point=Root("Delivery "+(i+1)).transform;
            point.SetParent(group.transform);
            point.position=P(-3.8f-i*7,1.28f,6.95f);
            game.supplies[i]=point;
        }
        // Each pile disappears with its final bottle.
        var centers=new[]{P(-8,0,4.56f),P(-14,0,5.08f),P(-20.8f,0,5.25f),P(-1.36f,0,5.8f),P(-24.4f,0,4.4f)};
        int[] sizes={5,8,12,5,5};
        game.piles=new GameObject[centers.Length];
        var parent=Root("Street cleanup");
        var arc=new[]{P(-4.46f,.09f,3.88f),P(-5.08f,.09f,4.12f),P(-5.7f,.09f,4.15f),P(-6.25f,.09f,3.98f),P(-6.89f,.09f,3.82f)};
        for(int i=0;i<arc.Length;i++)game.plastic[i].position=arc[i];
        Part("Discarded bags",Bags);
        var model=group;
        for(int i=0;i<centers.Length;i++)
            game.piles[i]=i==0?model:Object.Instantiate(model);
        int index=5;
        for(int i=0;i<centers.Length;i++){
            var pile=game.piles[i];
            pile.name="Pile "+(i+1);
            pile.transform.SetParent(parent.transform);
            pile.transform.position=centers[i];
            pile.transform.rotation=Quaternion.Euler(0,(i%3-1)*17,0);

            for(int j=0;j<sizes[i];j++){
                float a=(j%6-2.5f)*.54f;
                float r=.86f+.47f*(j/6);
                var bottle=game.plastic[index++];
                bottle.position=pile.transform.TransformPoint(P(Mathf.Sin(a)*r,.095f,.37f-Mathf.Cos(a)*r));
                bottle.SetParent(pile.transform);
            }
        }
    }

    void Bags(){
        C(0xb58e74,0,.077f,.24f,1.04f,.009f,1.04f,9);
        foreach(int s in new[]{-1,1}){
            float x=s*.34f, h=s<0?.58f:.44f;
            Bush( x,.09f,.48f,h,0x39394a);
            C(gold,x,.09f+h*1.4f,.48f,.09f,.08f,.12f,6);
            C(dark,x,.17f+h*1.4f,.48f,.08f,.14f,.21f,6);
        }
        B(0xbc7844,.65f,.09f,.93f,.68f,.55f,.54f,25);
        B(0xffdc93,.65f,.09f,.93f,.16f,.56f,.56f,25);
    }

    void Gardens(){
        for(int h=0;h<4;h++){
            float x=-2-h*7;
            foreach(int sign in new[]{-1,1}){
                float a=x+sign*2.14f;
                B(leaf,a,0,7.97f,2.56f,.19f,.89f);
                B(ivory,a,.43f,7.58f,2.65f,.11f,.1f);
                for(int j=-3;j<=3;j++){
                    float b=a+j*.38f;
                    B(ivory,b,.09f,7.53f,.22f,.68f,.12f);
                    B(ivory,b,.72f,7.53f,.158f,.158f,.12f,0,45);
                    Bush(b,.18f,8.03f,.48f,j%2==0?leaf:0x77bd36);
                    if(j%2==0)Bush(b,.81f,7.95f,.14f,h%2==0?red:gold);
                }
                Block(a,7.87f,2.6f,.85f,.6f);
            }
            B(wood,x+.91f,0,7.2f,.11f,1,.12f);
            B(red,x+.91f,.94f,7.2f,.49f,.34f,.38f);
            B(dark,x+.91f,1.12f,6.999f,.31f,.063f,.04f);
        }
    }

    void Bins(){
        for(int j=0;j<4;j++){
            float x=-3.8f-j*7;
            B(0x16736b,x,.19f,6.95f,1.78f,1.04f,.96f);
            B(teal,x,1.17f,6.95f,1.91f,.12f,1.06f);
            B(dark,x,1.29f,6.95f,1.66f,.02f,.88f);
            B(teal,x,1.28f,7.45f,1.88f,.59f,.09f);
            foreach(int s in new[]{-1,1}){
                B(dark,x+s*.69f,.07f,6.83f,.23f,.25f,.42f);
                B(ivory,x+s*.74f,.83f,6.45f,.14f,.21f,.08f);
            }
            B(ivory,x,.53f,6.45f,.23f,.43f,.06f);
            B(ivory,x,.96f,6.45f,.11f,.1f,.06f);
            Block(x,6.95f,1.82f,1.3f,1);
        }
    }

    void Cafe(){
        B(0xecc593,19,.01f,10,6.6f,.13f,9);
        B(0xffd789,19,.14f,12.5f,5,2.98f,3.5f);
        Block(19,12.5f,5,3,3.5f);
        B(0x513e42,19,1.12f,10.72f,4.07f,1.57f,.14f);
        B(wood,19,1,10.51f,4.4f,.21f,.58f);
        B(red,19,3.12f,12.5f,5.42f,.4f,3.96f);
        B(ivory,19,3.52f,12.5f,5.15f,.15f,3.65f);
        for(int i=-4;i<=4;i++){
            int color=i%2==0?ivory:red;
            B(color,19+i*.57f,2.65f,10.18f,.57f,.2f,1.44f);
            B(color,19+i*.57f,2.41f,9.51f,.57f,.3f,.13f);
        }
        C(ivory,19,3.67f,12,.59f,1.17f,.91f,14);
        C(wood,19,4.84f,12,.8f,.01f,.8f,14);
        B(ivory,19.94f,4.04f,12,.65f,.49f,.18f);
        foreach(float x in new[]{17.5f,20.5f}){
            C(wood,x,.14f,8,.11f,2.3f,.09f);
            C(ivory,x,.84f,8,.85f,.12f,.85f,12);
            C(x<19?gold:teal,x,2.27f,8,1.34f,.56f,.11f,12);
            Block(x,8,1.52f,1,1.52f);
            foreach(int s in new[]{-1,1}){
                C(wood,x+s,.14f,8,.11f,.38f,.11f);
                C(red,x+s,.52f,8,.29f,.13f,.29f);
            }
        }
    }

    void Paths(){
        B(0x756f76,31,-.07f,-12,7,.11f,21);
        B(0x756f76,26,-.07f,-21,5,.1f,6);
        for(int i=0;i<6;i++){
            B(ivory,31,.045f,-4-i*3,.13f,.02f,1.46f);
            B(ivory,27.65f,.045f,-4-i*3,.12f,.02f,3);
        }
        for(int i=0;i<6;i++){
            B(ivory,-33+i*1.1f,0,-2.42f,1.06f,.07f,1.54f);
            B(0xf0c291,-33+i*1.1f,0,-3.96f,1.06f,.07f,1.5f);
        }
        for(int i=0;i<6;i++){
            Tree(-36+i*2.8f,-7-(i%2),.91f);
            Bush(-36+i*2.8f,.02f,-6,.85f,leaf);
        }
        for(int i=0;i<6;i++){
            float x=-22+i*7.7f;
            B(0xf3c687,x,.042f,-16,7.6f,.02f,1.85f);
            B(ivory,x,.042f,-17,7.6f,.02f,.15f);
        }
        for(int i=0;i<4;i++){
            float x=-18.5f+i*5;
            B(dark,x,0,-15.1f,.13f,1.18f,.13f);
            B(gold,x,.86f,-15.1f,.16f,.22f,.16f);
        }
    }

    void Buyback(){
        // Side hatch visible from the crossing.
        B(dark,-11.45f,1,-4.28f,.16f,1.66f,2.25f);
        B(gold,-11.2f,.83f,-4.28f,.75f,.22f,2.55f);
        B(gold,-11.28f,2.61f,-4.28f,.96f,.2f,2.58f);
        B(teal,-14,3.66f,-5,3.04f,1.17f,.31f);
        for(int i=-1;i<=1;i++){
            B(ivory,-14+i*.69f,3.86f,-5.18f,.39f,.55f,.11f);
            B(ivory,-14+i*.69f,4.41f,-5.18f,.2f,.19f,.11f);
        }
        foreach(float z in new[]{-5.5f,-8.6f}){
            for(int i=0;i<4;i++)
                B(wood,-17.85f,.08f,z-.54f+i*.36f,2.3f,.19f,.32f);
            for(int i=0;i<3;i++)for(int j=0;j<2;j++){
                float x=-18.56f+i*.72f;
                B(j==0?blue:0x3194be,x,.27f+j*.67f,z,.68f,.64f,1.24f);
                B(ivory,x,.27f+j*.67f,z,.09f,.65f,1.25f);
            }
            Block(-17.85f,z,2.3f,1.6f,1.48f);
        }
    }

    void LoadingDock(){
        B(0x837f84,26,0,-7,3,.65f,8);
        Block(26,-7,3,.65f,8);
        for(int i=0;i<10;i++){
            B(i%2==0?gold:dark,27.45f,.21f,-3.4f-i*.8f,.22f,.48f,.8f);
            B(i%2==0?gold:dark,24.65f+i*.3f,.22f,-10.99f,.29f,.46f,.08f);
        }
        for(int i=0;i<3;i++){
            B(teal,24.77f,.65f,-4-i*3,.22f,3,.22f);
            B(ivory,27.15f,.65f,-4-i*3,.21f,3,.21f);
        }
        B(teal,26,3.65f,-7,3.71f,.23f,8.42f);
        for(int i=0;i<3;i++)for(int j=0;j<=i;j++){
            B(0xbd804a,26,.66f+j*.83f,-5-i*1.26f,1.28f,.8f,1.19f);
            B(0xfed68e,26,.66f+j*.83f,-5-i*1.26f,.22f,.81f,1.2f);
        }
    }
}
}
