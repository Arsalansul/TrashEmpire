using System;
using UnityEditor;
using UnityEngine;

namespace TrashEmpire
{
    public partial class DistrictBuilder
    {
        // Update the shared prefab meshes without replacing scene instances or their colliders.
        [MenuItem("Trash Empire/Rebuild kiosk signs")]
        public static void RebuildKiosks()
        {
            var builder = new DistrictBuilder();
            builder.RebuildCounter("Corner services",builder.CornerServices);
            builder.RebuildCounter("Playground sales",builder.PlaygroundKiosk);
            builder.RebuildCounter("Market recycling",builder.MarketKiosk);
            builder.RebuildCounter("Metal exchange",()=>builder.Exchange(false));
            builder.RebuildCounter("Air freight",()=>builder.Exchange(true));
            AssetDatabase.SaveAssets();
        }

        void RebuildCounter(string label, Action draw)
        {
            group = new GameObject(label);
            try { draw(); SaveMesh(label); }
            finally { UnityEngine.Object.DestroyImmediate(group); }
        }

        void PlaygroundKiosk()
        {
            Counter(Kiosk.Playground,0,2,1,1.8f,0xeb6925,0xffa323);
            Block(0,0,2,1.6f,1);

        }

        void Counter(Kiosk kiosk,float z,float width,float depth,float height,int paint,int trim)
        {
            float front=z-depth*.5f,top=height-.42f;
            float opening=width*.66f;
            Cap(navy,0,0,z,width+.06f,.22f,depth+.05f);
            B(paint,0,.2f,z,width,top-.2f,depth);
            B(ink,0,top*.34f,front-.04f,opening+.14f,top*.61f,.13f);
            B(0x0e2235,0,top*.47f,front-.12f,opening-.09f,top*.38f,.06f);
            Cap(trim,0,top*.33f,front-.21f,opening+.34f,.17f,.57f);
            for(int j=-2;j<=2;j++) B(steel,j*opening*.18f,top*.33f+.17f,front-.3f,.07f,.032f,.34f);
            foreach(int side in new[]{-1,1}){
                float x=side*(width*.5f-.12f);
                B(trim,x,.21f,front-.04f,.16f,top-.21f,.16f);
                B(ink,x,top*.58f,front-.15f,.24f,.36f,.12f);
                B(0x82f480,x,top*.58f+.13f,front-.22f,.16f,.15f,.04f);
            }
            B(ink,0,top,z,width+.23f,.09f,depth+.26f);
            Cap(trim,0,top+.09f,z,width+.47f,.33f,depth+.5f);
            Cap(paint,0,height,z,width+.13f,.09f,depth+.12f);
            int stripes=kiosk==Kiosk.Playground?7:9;
            float step=(width+.22f)/stripes;
            for(int i=0;i<stripes;i++){
                int color=i%2==0?paint:snow;
                float x=(i-(stripes-1)*.5f)*step;
                B(color,x,top+.035f,front-.29f,step,.17f,.5f);
                B(color,x,top-.11f,front-.53f,step*.98f,.22f,.09f);
            }
            ProductBoard(kiosk,trim,height+.09f,z+.09f);
        }

        void ProductBoard(Kiosk kiosk,int trim,float height,float z)
        {
            var trade = AssetDatabase.LoadAssetAtPath<ShiftConfig>(Dir+"Configs/Shift.asset").trade;
            var items = Array.FindAll((Cargo[])Enum.GetValues(typeof(Cargo)),c => trade.Destination(c)==kiosk);
            if (items.Length == 0) return;
            float w = items.Length*1.12f+.26f;
            B(navy,0,height,z,1.22f,.65f,.24f);
            int start = v.Count;
            B(ink,0,-.79f,.04f,w+.1f,1.54f,.27f);
            B(trim,0,-.73f,0,w,1.46f,.19f);
            B(0x18324b,0,-.64f,-.105f,w-.16f,1.28f,.08f);
            for (int i=0;i<items.Length;i++)
            {
                float x = (i-(items.Length-1)*.5f)*1.12f;
                if (i>0) B(0x48617a,x-.56f,-.44f,-.15f,.035f,.88f,.025f);
                ProductIcon(items[i],x);
            }
            var slope = Quaternion.Euler(47,0,0);
            for(int i=start;i<v.Count;i++) v[i]=P(0,height+.56f,z)+slope*v[i];
        }

        void ProductIcon(Cargo item,float x)
        {
            const int mint = 0x59ebad;
            switch(item)
            {
                case Cargo.Bottle:
                    const int tint = blue;
                    const float neck = .28f;
                    C(tint,x,-.49f,-.17f,.235f,.59f,.235f);
                    C(tint,x,.1f,-.17f,.235f,.15f,neck*.5f);
                    B(tint,x,.24f,-.18f,neck,.17f,.15f);
                    B(red,x,.41f,-.19f,neck+.08f,.1f,.18f);
                    B(ivory,x,-.32f,-.403f,.4f,.23f,.035f);
                    break;
                case Cargo.Glass:
                    B(mint,x,-.5f,-.2f,.52f,.54f,.16f);
                    C(mint,x,.04f,-.2f,.26f,.15f,.09f);
                    B(mint,x,.18f,-.2f,.18f,.26f,.14f);
                    B(gold,x,.43f,-.2f,.26f,.09f,.18f);
                    B(ivory,x-.16f,-.38f,-.3f,.06f,.35f,.03f);
                    break;
                case Cargo.SortedGlass:
                    foreach(int side in new[]{-1,1})
                        B(mint,x+side*.25f,-.38f,-.2f,.25f,.65f,.12f,0,side*-21);
                    B(ivory,x,.08f,-.26f,.24f,.41f,.1f,0,-8);
                    break;
                case Cargo.Flakes:
                    for (int i=0;i<5;i++)
                    {
                        float px = x+(i%2==0 ? -.21f : .21f);
                        B(i==4 ? ivory : blue,i==4 ? x : px,
                            i==4 ? .25f : -.42f+i/2*.34f,-.2f,.28f,.24f,.12f,0,24-i*17);
                    }
                    break;
                case Cargo.Cardboard:
                    B(0xcf7738,x,-.35f,-.2f,.81f,.68f,.15f);
                    B(0xffbf61,x,.1f,-.29f,.81f,.23f,.05f);
                    B(ivory,x,-.04f,-.33f,.16f,.38f,.05f);
                    break;
                case Cargo.Bale:
                    for (int j=0;j<4;j++) B(j%2==0 ? wood : 0xffbd62,x,-.34f+j*.18f,-.2f,.87f,.16f,.14f);
                    foreach(int sign in new[]{-1,1}) B(ivory,x+.23f*sign,-.36f,-.29f,.08f,.76f,.06f);
                    break;
                case Cargo.Block:
                    B(red,x,-.33f,-.22f,.87f,.58f,.16f);
                    B(0xff9570,x,.15f,-.31f,.87f,.13f,.04f);
                    foreach(int sign in new[]{-1,1}) B(red,x+.24f*sign,.25f,-.24f,.19f,.13f,.12f);
                    break;
            }
        }
    }
}
