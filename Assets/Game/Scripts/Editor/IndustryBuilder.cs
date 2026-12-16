using UnityEngine;
namespace TrashEmpire
{
    public partial class DistrictBuilder
    {
        void Industrial()
        {
            Bake("Sorting works", () =>
            {
                Slab(0x989399, 0, 0, 42, 35, .035f);
                Ring(14, 9, 4, 1.8f);
                for (int i = -1; i <= 1; i++)
                {
                    int x = i * 7;
                    B(0xce6444, x, 0, 10, 6.97f, 6.6f, 8);
                    foreach (int s in new[] { -1, 1 }) B(navy, x + s * 1.78f, 7.13f, 10, 4.1f, .32f, 8.5f, 0, -s * 24);
                    Face(0xce6444, P(x - 3.5f, 6.6f, 6), P(x, 8.25f, 6), P(x + 3.5f, 6.6f, 6));
                    B(navy, x, .04f, 5.96f, 4.7f, 3.53f, .27f);
                    for (int k = -2; k <= 2; k++) B(blue, x + k * 1.2f, 4.1f, 5.94f, 1.1f, 1.39f, .24f);
                    Block(x, 10, 7, 7, 8);
                    int color = i < 0 ? blue : i == 0 ? gold : leaf;
                    B(navy, x, .38f, -2, 2.4f, .62f, 10);
                    for (int j = 0; j < 13; j++)
                    {
                        B(0x77879a, x, 1, -6.47f + j * .75f, 2.16f, .09f, .68f);
                        if (j % 2 == 0) Bush(x, 1.1f, -6.47f + j * .75f, .44f, color);
                    }
                    B(color, x, 0, -7, 3.4f, 1.67f, 2.24f);
                    B(dark, x, 1.67f, -7, 3, .05f, 1.9f);
                    for (int j = 0; j < 5; j++) Bush(x - 1.18f + j * .56f, 1.71f, -7, .39f, color);
                    Block(x, -2, 2.5f, 1.2f, 10);
                    for (int j = -1; j <= 1; j++) B(gold, x + j * 2.31f, .08f, -2, .13f, .01f, 10);
                }
                for (int j = 0; j < 2; j++)
                {
                    for (int k = 0; k < 7; k++) C(k % 2 == 0 ? red : ivory, 12 + j * 3, k * 1.58f, 11, 1, 1.58f, 1, 12);
                    B(gold, -19 + j * 7, 0, 1, .56f, 6, .67f);
                }
                B(gold, -15.5f, 6, 1, 9, .87f, .88f);
                C(dark, -15.5f, 3, 1, .11f, 3, .11f);
                Bush(-15.5f, 2, 1, 1, dark);
                foreach (int s in new[] { -1, 1 }) B(dark, -15.5f + s * .97f, 1.56f, 1, .34f, 1.8f, .5f, 0, s * 33);
            });
            Bake("Hauler", Truck, 8, 4);
            for (int i = 0; i < 6; i++) Model("Glass", 3.5f + i * .45f, -12);
        }
    }
}
