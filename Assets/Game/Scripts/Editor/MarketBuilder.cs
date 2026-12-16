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
            Bake("Cardboard press", () => Machine(-1), -12, 0);
            for (int j = 0; j < 16; j++) Model("Cardboard", -7 + j % 8 * 2, -10 - j % 3, 1.36f, j * 47);
            Bake("Delivery van", Truck, 7, 9);
        }
    }
}
