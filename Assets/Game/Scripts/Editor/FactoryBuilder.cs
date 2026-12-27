using UnityEditor;
using UnityEngine;

namespace TrashEmpire
{
    public partial class DistrictBuilder
    {
        [MenuItem("Trash Empire/Create factory")]
        static void CreateFactory()
        {
            var config = AssetDatabase.LoadAssetAtPath<ShiftConfig>(Dir+"Configs/Shift.asset");
            if (config.factory) return;
            var b = new DistrictBuilder { mat = AssetDatabase.LoadAssetAtPath<Material>(Dir+"Art/Materials/Daylight.mat") };
            var p = ScriptableObject.CreateInstance<FactoryPlan>();
            p.worker = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath("Assistant")).transform;
            p.sorter = b.Module("Glass sorter",()=>b.Station(p,false)).transform;
            p.mold = b.Module("Crate molder",()=>b.Station(p,true)).transform;
            p.crate = b.Module("Recycled crate",()=>
            {
                b.B(navy,0,0,0,.83f,.29f,.63f);
                foreach(int side in new[]{-1,1})
                    b.B(teal,0,.04f,side*.32f,.84f,.19f,.04f);
                for(int i=-2;i<=2;i++) b.B(blue,i*.18f,0,0,.05f,.29f,.71f);
                b.B(gold,0,.28f,0,.94f,.05f,.76f);
                b.B(navy,0,.33f,0,.77f,.005f,.57f);
            }).transform;
            p.sortedGlass = b.Module("Sorted glass",()=>
            {
                b.B(navy,0,0,0,.65f,.13f,.45f);
                for(int i=-1;i<=1;i++)
                    b.C(i==0 ? blue : green,i*.2f,.13f,0,.09f,.18f,.07f,6);
            }).transform;
            AssetDatabase.CreateAsset(p,Dir+"Configs/Factory.asset");
            config.factory = p;
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        void Station(FactoryPlan p,bool molding)
        {
            int paint = molding ? 0xf07823 : teal;
            Block(0,0,3.8f,2.3f,1.75f);
            B(navy,0,0,0,4,.32f,1.95f);
            B(paint,0,.32f,0,3.9f,1.48f,1.83f);
            B(dark,0,.65f,-.94f,3.25f,.84f,.1f);
            Cap(gold,0,1.8f,0,4.12f,.21f,2);
            if (molding)
            {
                foreach(int s in new[]{-1,1}) C(ivory,s*1.36f,2,0,.17f,1.08f,.17f);
                for(int j=-2;j<=2;j++) B(steel,j*.48f,3.33f,0,.21f,.1f,1.24f);
                Cap(navy,0,3,0,3.44f,.33f,1.6f);
                C(gold,0,2.52f,0,.39f,.54f,.39f);
                B(paint,0,2.24f,0,2,.29f,1.44f);
            }
            else
            {
                for(int i=-1;i<=1;i++)
                {
                    int color = i<0 ? teal : i==0 ? blue : green;
                    C(navy,i*1.08f,2,0,.46f,.15f,.4f,8);
                    C(ivory,i*1.08f,2.44f,0,.35f,.11f,.35f,8);
                    C(color,i*1.08f,2,0,.32f,.81f,.34f,8);
                    C(color,i*1.08f,2.8f,0,.34f,.24f,.15f,8);
                    C(ivory,i*1.08f,3.04f,0,.15f,.28f,.15f,8);
                }
            }
            for(int i=-3;i<=3;i++) B(ivory,i*.41f,.76f,-1,.18f,.55f,.1f,0,-30);
            foreach(var pad in new[]{p.intake,p.output})
            {
                int sign = pad == p.intake ? 1 : -1;
                C(ivory,pad.x,.055f,pad.z,1,.025f,1,16);
                C(sign>0 ? teal : gold,pad.x,.08f,pad.z,.91f,.025f,.91f,16);
                foreach(int s in new[]{-1,1}) Slab(ivory,pad.x+s*.18f,pad.z,.59f,.17f,.12f,sign*s*42);
            }
        }
    }
}
