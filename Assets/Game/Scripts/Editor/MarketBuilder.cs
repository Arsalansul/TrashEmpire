using UnityEngine;
namespace TrashEmpire
{
    public partial class DistrictBuilder
    {
        void MarketSquare()
        {
            Bake("Market lanes", () =>
            {
                Slab(paving, 0, 0, 42, 35, .02f); Ring(12, 5, 4, 1.65f);
                Slab(asphalt, 0, -.8f, 19, 4.7f, .074f);
                for (int i = -5; i <= 5; i++) Slab(ivory, i * 1.78f, -.7f, .1f, 4, .086f, 13);
                foreach (int s in new[] { -1, 1 })
                {
                    for (int i = 0; i < 3; i++) Flowers(s * (3 + i * 2.1f), -3.34f);
                    Lamp(9 * s, -3); Lamp(s * 9, 1);
                }
                for (int i = -3; i <= 3; i++) Slab(ivory, i * .4f, 3, .22f, 3.35f, .09f);
                B(blue, 0, 2, -2, 3.3f, .23f, 2.5f);
                foreach (int s in new[] { -1, 1 }) B(navy, 1.48f * s, 0, -2, .1f, 2.1f, 2.4f);
                for (int i = -1; i <= 1; i++)
                {
                    B(0xaebbc8, i, .38f, -2, .78f, .55f, 1.5f); B(red, i, .97f, -2.75f, .86f, .12f, .1f);
                }
            });
            Bake("Supermarket facade",SupermarketFacade);
            MarketStorage();
            shift.deliveryVan = Bake("Delivery van", Truck, 2, 12).transform;
        }

        void SupermarketFacade()
        {
                B(ivory, 1, 0, 11, 25, 5.8f, 8); Block(1, 11, 25, 6, 8);
                Cap(red, 1, 5.1f, 11, 25.6f, .82f, 8.4f);
                Slab(navy, 1, 11, 24.7f, 7.4f, 5.96f);
                for (int i = -8; i <= 5; i++)
                {
                    B(blue, i * 1.22f, .36f, 6.97f, 1.13f, 3.19f, .14f);
                    B(i % 2 == 0 ? red : ivory, i * 1.22f, 3.46f, 6.43f, 1.22f, .57f, 1.24f);
                }
                B(ink,0,4.08f,6.94f,3.69f,1.46f,.23f);
                // Tilt the sign toward the play camera.
                int signStart=v.Count;
                Cap(0xd62326,0,-1.64f,0,5.5f,3.28f,.41f);
                B(gold,0,1.46f,0,5.38f,.14f,.48f);
                B(ivory,0,.85f,-.25f,3,.18f,.12f);
                B(ivory,.14f,-.25f,-.25f,2.14f,.18f,.12f);
                B(ivory,-1.58f,.94f,-.25f,.64f,.18f,.12f);
                for(int i=-1;i<=2;i++) B(ivory,i*.74f-.26f,.05f,-.25f,.16f,.94f,.12f,0,8-i*9);
                B(ivory,.06f,.35f,-.25f,2.52f,.14f,.12f);
                foreach(int side in new[]{-1,1}) B(ivory,.12f+side*.79f,-.82f,-.25f,.35f,.35f,.12f);
                for(int i=signStart;i<v.Count;i++) v[i]=P(0,5.74f,6.13f)+Quaternion.Euler(40,0,0)*v[i];
                foreach (int s in new[] { -1, 1 })
                {
                    for(int i=0;i<5;i++) B(steel,10+s*1.57f,2.04f+i*.28f,6.48f,2.39f,.23f,.14f);
                    for(int i=0;i<4;i++) B(ink,10+s*1.57f+i*.66f-.98f,3.62f,6.61f,.23f,.28f,.28f,0,-28);
                    B(gold, 10 + s * 1.57f, 0, 6.81f, 2.92f, 3.94f, .21f);
                    B(dark, 10 + s * 1.57f, 0, 6.65f, 2.55f, 3.51f, .22f);
                    Flowers(s * 4.9f, 5.88f);
                }
                B(navy, -16, 4.1f, 5, 6, .36f, 14);
                for (int i = 0; i < 4; i++)
                {
                    B(gold, -18, 0, i * 3 - 1, .21f, 4.1f, .24f);
                    B(gold, -14, 0, i * 3 - 1, .21f, 4.1f, .24f);
                    for (int j = 0; j < 3; j++) B(0xbb7942, -16, j * 1.1f, i * 3, 2.54f, 1.04f, 2.18f);
                }
                Block(-16, 4, 4.5f, 4, 13);
                BayLights(10,4.25f,6.68f,1.55f);
                for(int i=-7;i<=5;i++){
                    if(Mathf.Abs(i)<2) continue;
                    B(i%2==0?0xe52428:snow,i*1.22f,3.31f,5.83f,1.22f,.4f,.25f);
                }
                foreach(int s in new[]{-1,1}){
                    B(gold,s*1.34f,0,6.4f,.17f,3.24f,.29f);
                    B(0xffa325,s*4.88f,1.15f,6.41f,1.48f,1.61f,.17f);
                    B(snow,s*4.88f,1.28f,6.29f,.13f,1.22f,.09f,0,-34);
                    for(int k=-1;k<=1;k+=2) B(snow,s*4.88f+k*.32f,1.76f-k*.35f,6.29f,.25f,.26f,.08f);
                }
                B(navy,0,0,6.4f,2.62f,.14f,1.1f);
                // Frame the three skylights from DrawMarketProps.
                for(int i=0;i<3;i++){
                    float z=3.87f*i;
                    B(steel,-16,4.46f,z,5.86f,.11f,2.33f);
                    B(ivory,-16,4.61f,z,.1f,.06f,2.1f);
                }
                foreach(int s in new[]{-1,1}){
                    RoofFan(1+s*10,5.96f,12.9f);
                    RoofFan(1+s*8,5.96f,12.9f);
                    B(steel,1+s*9,5.96f,11.44f,3.6f,.22f,.36f);
                    B(steel,1+s*9,5.96f,12,.36f,.22f,1.2f);
                    B(ivory,1+s*12.55f,5.92f,11,.15f,.11f,8.15f);
                }
                for(int i=-1;i<=1;i++){
                    Cap(ink,i*2.26f,5.96f,11.5f,2.19f,.21f,3.65f);
                    B(0x478cb5,i*2.26f,6.17f,11.5f,1.94f,.06f,3.36f);
                    B(steel,i*2.26f,6.23f,11.5f,2,.05f,.12f);
                }
        }

        GameObject MarketStorage() => Bake("Market pallet storage", () =>
        {
            Slab(0x637488,0,0,3,3.4f,.11f);
            foreach (int side in new[]{-1,1})
            {
                Slab(ivory,side*1.41f,0,.08f,3.24f,.12f);
                Slab(ivory,0,side*1.58f,2.8f,.08f,.12f);
                for (int i=-4;i<=4;i++)
                    Slab(gold,side*1.22f,i*.32f,.23f,.14f,.12f,32);
                float z=side*.76f;
                for (int i=-1;i<=1;i++) B(wood,i*.82f,.11f,z,.18f,.14f,1.36f);
                for (int i=-2;i<=2;i++) B(0xe4ac68,0,.25f,z+i*.28f,2,.09f,.24f);
                int rows=side>0 ? 3 : 1;
                for (int row=0;row<rows;row++)
                {
                    float y=.34f+row*.57f;
                    foreach (int column in new[]{-1,1})
                    {
                        float x=column*.48f;
                        B(row%2==0 ? 0xc17b43 : 0xd99450,x,y,z,.93f,.55f,1.2f);
                        B(0xffce83,x,y+.55f,z,.16f,.015f,1.2f);
                        B(ivory,x+.23f,y+.14f,z-.61f,.24f,.18f,.025f);
                    }
                }
                // Shipping straps distinguish stored cartons from loose pickups.
                foreach (int column in new[]{-1,1})
                    B(navy,column*.68f,.28f,z,.08f,rows*.57f+.09f,1.26f);
                Block(0,z,2,.34f+rows*.57f,1.36f);
            }
        }, -13.8f,-11);
    }
}
