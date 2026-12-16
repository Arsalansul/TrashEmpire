using UnityEngine;
namespace TrashEmpire
{
    public partial class DistrictBuilder
    {
        void Airport()
        {
            Bake("Terminal", () =>
            {
                Slab(0xa4a4a7, 0, 0, 42, 35, .023f);
                Slab(asphalt, 17, 0, 5.6f, 34, .044f);
                for (int i = -7; i <= 7; i++) Slab(ivory, 17, i * 2, .18f, 1, .061f);
                for (int i = -1; i <= 1; i++)
                {
                    int x = i * 8;
                    B(ivory, x, 0, 12, 7.82f, 4.7f, 7);
                    B(navy, x, 0, 8.43f, 6.8f, 4.23f, .2f);
                    B(0x2975c5, x, 4.6f, 12, 7.83f, .73f, 7.33f);
                    foreach (int s in new[] { -1, 1 }) B(gold, x + 3.37f * s, 0, 8.27f, .18f, 4.39f, .18f);
                    Block(x, 12, 8, 5, 7);
                }
                B(ivory, -16, 0, 4, 6, 4, 13);
                for (int j = 0; j < 6; j++) B(blue, -12.94f, .91f, -1 + j * 1.93f, .14f, 2.78f, 1.8f);
                C(ivory, -16, 4, 6, 1.31f, 5, .88f);
                C(navy, -16, 9, 6, 1.31f, .57f, 2.04f);
                C(blue, -16, 9.57f, 6, 2.04f, 1.61f, 2.28f);
                C(navy, -16, 11.18f, 6, 2.38f, .51f, 2.38f);
                C(ivory, -16, 11.69f, 6, .09f, 2, .09f);
                for (int i = -4; i <= 4; i++)
                {
                    C(red, i * 2, .05f, -9, .32f, .92f, .09f);
                    C(ivory, i * 2, .45f, -9, .23f, .17f, .19f);
                    Slab(gold, i * 2, -10, 1.4f, .14f, .063f);
                }
            });
            var plane = Obj("Airliner", 0, -1);
            plane.transform.localRotation = Quaternion.Euler(0, -18, 0);
            for (int i = -3; i <= 3; i++)
            {
                int section = i;
                var body = Bake("Fuselage " + (i + 4), () =>
                {
                    float x = section * 3;
                    float r = section == -3 ? .64f : 1.68f;
                    C(ivory, x - 1.5f, 3, 0, r, 3, section == 3 ? .53f : 1.68f, 16, true);
                    if (Mathf.Abs(section) < 3)
                    {
                        for (int j = -1; j <= 1; j++) B(navy, x + j * .82f, 3.18f, -1.649f, .44f, .46f, .085f);
                        B(blue, x, 2.34f, -1.6f, 3, .26f, .08f);
                    }
                    if (section == -3)
                    {
                        C(ivory, -11, 3, 0, .21f, .5f, .64f, 16, true);
                        B(navy, -9.06f, 3.24f, -1.15f, 1.8f, .51f, .14f, 19);
                    }
                    if (section == 3)
                    {
                        B(0x185ab4, 9.12f, 3.47f, 0, 2.54f, 4.5f, .48f, 0, -21);
                        B(ivory, 9.45f, 5.65f, 0, 2.71f, .42f, .51f, 0, 14);
                        B(ivory, 8.81f, 3, 0, 2.2f, .23f, 7);
                    }
                });
                body.transform.SetParent(plane.transform, false);
            }
            foreach (int s in new[] { -1, 1 })
            {
                var wing = Bake(s < 0 ? "Port wing" : "Starboard wing", () =>
                {
                    B(ivory, 1.3f, 2.44f, 4.34f * s, 3.1f, .28f, 8.6f, 19 * s);
                    C(ivory, -2, 1.78f, 4.64f * s, 1, 2.83f, .82f, 14, true);
                    C(navy, -2.04f, 1.78f, 4.64f * s, .81f, .14f, .81f, 14, true);
                    B(gold, 2, 0, 1.94f * s, .51f, 2.45f, .48f);
                    C(dark, 2, .62f, 1.94f * s, .62f, .46f, .62f, 10, true);
                });
                wing.transform.SetParent(plane.transform, false);
            }
            Bake("Airport service", Truck, 4, 2);
        }
    }
}
