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
            Bake("Supermarket facade", () =>
            {
                B(ivory, 1, 0, 11, 25, 5.8f, 8); Block(1, 11, 25, 6, 8);
                B(red, 1, 5.1f, 11, 25.6f, .82f, 8.4f);
                Slab(navy, 1, 11, 24.7f, 7.4f, 5.96f);
                for (int i = -8; i <= 5; i++)
                {
                    B(blue, i * 1.22f, .36f, 6.97f, 1.13f, 3.19f, .14f);
                    B(i % 2 == 0 ? red : ivory, i * 1.22f, 3.46f, 6.43f, 1.22f, .57f, 1.24f);
                }
                B(red, 0, 4.18f, 6.6f, 5.2f, 2.85f, .45f);
                B(ivory, 0, 5.15f, 6.32f, 2.4f, .99f, .15f);
                foreach (int s in new[] { -1, 1 })
                {
                    B(ivory, s * .77f, 4.64f, 6.31f, .34f, .3f, .18f);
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
            });
            MarketStorage();
            shift.deliveryVan = Bake("Delivery van", Truck, 2, 12).transform;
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
