using UnityEngine;
using UnityEditor;

namespace TrashEmpire
{
    public partial class DistrictBuilder
    {
        [MenuItem("Trash Empire/Refresh airport motion")]
        public static void BuildAirportMotion()
        {
            if(Application.isPlaying) return;
            var b=new DistrictBuilder { mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Art/Materials/Daylight.mat") };
            var config=AssetDatabase.LoadAssetAtPath<ShiftConfig>(Dir+"Configs/Shift.asset");
            var plan=config.salvage;
            GameObject Part(string key,System.Action draw){
                if(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(key))) b.Redraw(key,draw);
                return b.Module(key,draw);
            }
            plan.electronics=Part("Avionics case",b.Avionics);
            plan.airportTug=Part("Apron tug",b.Tug);
            plan.servicePlane=Part("Service plane",b.ServicePlane);
            plan.propeller=Part("Nose propeller",b.Propeller);
            plan.runwayLights=Part("Runway lamps",b.Lamps);
            plan.beacon=Part("Control beacon",b.Beacon);
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssetIfDirty(config);
        }

        void Avionics()
        {
            Cap(ink,0,0,0,1.3f,.68f,.88f);
            Cap(0xf9a523,0,.58f,0,1.34f,.16f,.91f);
            B(navy,0,.73f,0,.59f,.14f,.18f);
            B(0x69e3ff,0,.17f,-.46f,.65f,.26f,.05f);
            foreach(int s in new[]{-1,1}) B(steel,.49f*s,.08f,0,.1f,.68f,.96f);
        }

        void Tug()
        {
            Cap(ink,0,.21f,0,1.38f,.37f,2.86f);
            Cap(gold,0,.54f,0,1.46f,.22f,2.87f);
            B(steel,0,.76f,-.57f,1.31f,.09f,1.61f);
            Cap(lemon,0,.76f,1.14f,1.4f,.52f,.53f);
            B(ink,0,.8f,.36f,.81f,.73f,.18f);
            B(teal,0,.88f,.62f,.62f,.65f,.47f);
            C(0xfabb86,0,1.52f,.65f,.31f,.44f,.31f,8);
            C(gold,0,1.91f,.65f,.4f,.22f,.26f,8);
            foreach(int s in new[]{-1,1}){
                B(ink,s*.13f,1.73f,.94f,.06f,.08f,.055f);
                B(teal,s*.36f,1.18f,.85f,.15f,.18f,.51f);
                B(snow,s*.48f,.9f,1.41f,.3f,.17f,.09f);
                foreach(int k in new[]{-1,1}){
                    C(ink,s*.66f-.1f,.36f,k*.93f,.3f,.2f,.3f,10,true);
                    C(steel,s*.66f-.12f,.36f,k*.93f,.16f,.24f,.16f,8,true);
                }
            }
        }

        void ServicePlane()
        {
            // Fuselage rings run from the tail to the spinner.
            float[] z={-3.35f,-2.7f,-.76f,.95f,1.85f,2.16f};
            float[] r={.11f,.24f,.64f,.63f,.49f,.29f};
            Vector3 V(int k,int i)=>P(r[k]*Mathf.Cos(i*Mathf.PI/6),1.24f+r[k]*Mathf.Sin(i*Mathf.PI/6),z[k]);
            for(int k=1;k<z.Length;k++)
                for(int i=0;i<12;i++)
                    Face(k==5 || i>=7&&i<=10?azure:i==6||i==11?teal:snow,V(k-1,i),V(k-1,i+1),V(k,i+1),V(k,i));
            Cap(0x215075,0,1.54f,.49f,1.09f,.61f,1.49f);
            B(azure,0,2.13f,.51f,1.17f,.1f,1.5f);
            B(snow,0,1.66f,1.23f,.08f,.5f,.08f);
            B(azure,0,1.27f,-2.79f,.17f,1.18f,1);
            B(teal,0,2.43f,-2.8f,.21f,.16f,1.06f);
            foreach(int s in new[]{-1,1}){
                Cap(snow,s*2,1.18f,.02f,3.39f,.17f,1.26f);
                B(teal,s*2,1.35f,-.39f,3.32f,.04f,.17f);
                Cap(azure,s*3.64f,1.19f,0,.43f,.24f,1.31f);
                B(s<0?red:green,s*3.82f,1.4f,.28f,.14f,.1f,.22f);
                B(snow,s*.84f,1.31f,-2.7f,1.61f,.13f,.72f,s*9);
                B(ink,s*.71f,.32f,.28f,.12f,.88f,.15f,0,s*19);
                C(ink,s*.85f-.1f,.36f,.28f,.29f,.2f,.29f,10,true);
                B(snow,s*.54f,1.64f,.12f,.07f,.52f,.11f);
                B(snow,s*.52f,1.65f,1.18f,.1f,.5f,.1f);
            }
            B(ink,0,.32f,-2.33f,.1f,.84f,.13f);
            C(ink,-.1f,.3f,-2.33f,.21f,.2f,.21f,8,true);
        }

        void Propeller()
        {
            B(ink,0,-1.04f,0,.14f,2.08f,.07f);
            foreach(int s in new[]{-1,1}) B(lemon,0,s*.94f-.09f,0,.16f,.18f,.09f);
            Cap(gold,0,-.16f,0,.34f,.32f,.37f);
        }

        void Lamps()
        {
            for(int i=-7;i<=7;i++)
                foreach(int s in new[]{-1,1}){
                    int color=i==-7?0x40ff98:i==7?red:0xb3edff;
                    C(color,s*3,.22f,i*2,.2f,.16f,.15f,6);
                    C(snow,s*3,.38f,i*2,.11f,.06f,.06f,6);
                }
        }

        void Beacon()
        {
            B(navy,0,0,0,1.21f,.25f,.37f);
            foreach(int s in new[]{-1,1}) Cap(s<0?lemon:snow,s*.65f,.01f,0,.42f,.28f,.39f);
        }
    }
}
