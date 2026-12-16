using UnityEngine;
namespace TrashEmpire
{
    public partial class DistrictBuilder
    {
        void Crate(float x, float z, int height)
        {
            for (int j = 0; j < height; j++)
            {
                float y = .13f + j * .91f;
                B(0xba7140, x, y, z, 1.32f, .88f, 1.28f);
                for (int s = -1; s <= 1; s += 2) B(0xf2bd65, x + s * .51f, y, z, .115f, .91f, 1.31f);
                B(ivory, x, y + .29f, z - .65f, .49f, .31f, .04f);
            }
        }
        void Barrier(float x, float z, int length)
        {
            for (int i = 0; i < length; i++)
            {
                B(i % 2 == 0 ? gold : dark, x + i * .53f, .39f, z, .54f, .36f, .18f);
                if (i % 3 == 0) B(navy, x + i * .53f, 0, z, .11f, .96f, .14f);
            }
        }
        void AirUnit(float x, float y, float z)
        {
            B(0xdfe6e9, x, y, z, 2.22f, .81f, 1.68f);
            C(navy, x, y + .81f, z, .64f, .07f, .64f);
            for (int i = -2; i <= 2; i++) B(0x9baeba, x + i * .21f, y + .89f, z, .08f, .04f, .92f);
        }
        void GroundDetails()
        {
            Bake("Street furniture", () =>
            {
                foreach (int s in new[] { -1, 1 })
                {
                    for (int i = 0; i < 5; i++)
                    {
                        var x = s * (15.62f + i * 1.1f);
                        B(ivory, x, 1.02f, .705f, .93f, 1.13f, .12f);
                        B(blue, x, 1.12f, .62f, .78f, .92f, .08f);
                        B(ivory, x, 3.12f, .705f, .93f, 1.13f, .12f);
                        B(blue, x, 3.22f, .62f, .78f, .92f, .08f);
                    }
                    for (int i = 0; i < 5; i++)
                    {
                        Bush(s * (15.93f + i * .93f), .03f, .18f, .67f, leaf);
                        Bush(s * (15.93f + i * .93f), .88f, .02f, .16f, i % 2 == 0 ? gold : ivory);
                    }
                    for (int k = 0; k < 4; k++)
                    {
                        Bush(s * (1.94f + k * .71f), .08f, 3.54f, .46f, leaf);
                        Bush(s * (1.94f + k * .71f), .68f, 3.41f, .145f, k % 2 == 0 ? ivory : gold);
                    }
                    for (int i = 0; i < 5; i++) Slab(ivory, s * 1.65f, 12.31f + i * .98f, .22f, .92f, .081f);
                    Tree(19.73f * s, -14.91f);
                    Tree(19.73f * s, -6.66f);
                    Lamp(14.37f * s, 6.8f);
                    B(gold, s * 1.57f, 0, 16, .17f, 1.69f, .17f);
                }

                Crate(-12.52f, -11.1f, 2); Crate(-12.52f, -12.45f, 1);
                Barrier(-18.42f, -16.4f, 12);
                for (int j = 0; j < 3; j++) C(dark, 19, .1f + j * .32f, -7.8f, .54f, .31f, .54f);
            });
        }
        void CommerceDetails()
        {
            Bake("Shopping carts", () =>
            {
                foreach (int s in new[] { -1, 1 })
                {
                    AirUnit(s * 8, 5.97f, 10); AirUnit(s * 5.33f, 5.97f, 10);
                    Lamp(8 * s, -10); Flowers(6 * s, -13.7f);
                    for (int i = 0; i < 3; i++)
                    {
                        C(gold, 11 * s + i * .58f, 0, 5.96f, .11f, .85f, .11f);
                        C(navy, 11 * s + i * .58f, .45f, 5.96f, .12f, .26f, .12f);
                    }
                }
                for (int i = -2; i <= 2; i++)
                {
                    B(navy, i * 1.71f, 0, 6.69f, .14f, 3.42f, .1f);
                    B(ivory, i * 1.71f, 1.06f, 6.68f, 1.65f, .16f, .08f);
                }
                for (int i = -1; i <= 1; i++) for (int j = 0; j < 3; j++)
                    {
                        float z = -3.7f - j * .48f;
                        B(0xb0bec8, i, .24f, z, .76f, .54f, .42f);
                        B(red, i, .81f, z, .85f, .12f, .11f);
                        for (int k = -2; k <= 2; k++) B(navy, i + k * .14f, .27f, z - .225f, .067f, .42f, .045f);
                    }
                for (int i = 0; i < 3; i++)
                {
                    Crate(-18 + i * 1.53f, -4.43f, 3 - i); Crate(10 + i * 1.53f, -9.5f, i + 1);
                    Crate(16, -7 + i * 1.6f, 2);
                    B(blue, -16, 4.48f, i * 3.87f, 5.7f, .13f, 2.1f);
                }
                Barrier(9.2f, -11, 10);
                for (int j = 0; j < 3; j++)
                {
                    B(0xaec9db, 12 + j * 1.47f, .1f, -14, 1.44f, .17f, 2.4f);
                    for (int k = 0; k < 6; k++) B(navy, 11.35f + j * 1.47f + .25f * k, .21f, -15.18f, .06f, 1.46f, .08f);
                }
            });
        }
        void PlantDetails()
        {
            Bake("Sorting yard", () =>
            {
                foreach (int s in new[] { -1, 1 })
                {
                    Barrier(s * 7 - 2, -11, 9); Lamp(s * 11, -10);
                    for (int j = 0; j < 4; j++)
                    {
                        if (s < 0) continue;
                        Crate(-18 + j * 1.46f, -6.91f, j % 3 + 1);
                        C(blue, 11.8f + j * 1.3f, 0, -13, .56f, 1.38f, .56f);
                        C(ivory, 11.8f + j * 1.3f, .83f, -13, .575f, .19f, .575f);
                    }
                    C(ivory, 17, 0, 5 + s * 1.54f, 1.39f, 3, 1.39f);
                    for (int i = 0; i < 3; i++)
                    {
                        B(gold, 3.61f * s, 0, i * 3 - 3, .81f, 1.07f, .81f);
                        B(navy, 3.61f * s, 1.07f, i * 3 - 3, 1.61f, 1.14f, .44f);
                        B(teal, 3.61f * s, 1.24f, i * 3 - 3.24f, 1.35f, .84f, .11f);
                        B(gold, 3.61f * s, 1.39f, i * 3 - 3.31f, .88f, .14f, .04f);
                    }
                }
                for (int i = -1; i <= 1; i++)
                {
                    int x = i * 7;
                    for (int j = 0; j < 8; j++) B(j % 2 == 0 ? gold : dark, x - 2.1f + j * .59f, 3.49f, 5.74f, .6f, .43f, .2f);
                    foreach (int s in new[] { -1, 1 })
                    {
                        B(0x9babb4, x + 2.73f * s, 0, 5.41f, .28f, 5.93f, .31f);
                        for (int k = 0; k < 4; k++) B(navy, x + 2.73f * s, .72f + k * 1.4f, 5.41f, .35f, .15f, .36f);
                    }
                }
                Barrier(-6, -15, 24);
            });
        }
        void Apron()
        {
            Bake("Airfield equipment", () =>
            {
                for (int i = 0; i < 7; i++)
                {
                    B(i % 2 == 0 ? red : ivory, -16, 4 + i * .31f, 1, .27f, .32f, .26f);
                    for (int j = 0; j < 2; j++) B(blue, -18.6f + i * .87f, .49f + 1.62f * j, -2.56f, .77f, 1.45f, .17f);
                    B(0xadb5c3, -18.2f + i * .77f, .06f, -11, .09f, 2, .085f);
                }
                for (int j = -1; j <= 1; j++)
                {
                    float x = j * 8;
                    foreach (int s in new[] { -1, 1 }) B(ivory, x + .39f * s, 2.48f, 8.23f, .94f, .19f, .12f, 0, -s * 24);
                    B(ivory, x, 2.03f, 8.23f, .21f, 1.31f, .15f);
                    Slab(ivory, 17 + j * 1.27f, -13, .64f, 3, .06f);
                }
                for (int i = 0; i < 4; i++)
                {
                    Crate(-17 + i * 1.54f, -6, 1 + i % 2);
                    B(gold, -6, .14f + i * .39f, -7 + i * .53f, 2, .37f, .69f);
                    foreach (int s in new[] { -1, 1 }) B(navy, -6 + s * .94f, .14f + i * .39f, -7 + i * .53f, .1f, 1.06f, .1f);
                }
                foreach (int s in new[] { -1, 1 })
                {
                    Lamp(s * 10, -10);
                    Barrier(6 * s - 3, -13, 12);
                    Flowers(s * 4, -14);
                }
            });
        }
    }
}
