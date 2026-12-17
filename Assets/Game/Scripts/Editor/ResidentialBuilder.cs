using UnityEngine;
namespace TrashEmpire
{
    public partial class DistrictBuilder
    {
        static readonly Vector3 DropPoint = new(-12.55f, 0, -15);
        static readonly Vector3 SalePoint = new(0, 0, -12.44f);

        void PlantYard()
        {

            UnloadingBay(SalePoint, 90);
            Slab(0xb09188, -15, -11, 7.7f, 10, .08f);
            for (int i = 0; i < 7; i++)
            {
                B(dark, -18.8f, 0, -6.75f - 1.51f * i, .13f, .86f, .13f);
                B(gold, -18.8f, .61f, -6.75f - 1.51f * i, .13f, .14f, 1.52f);
            }
        }

        void RecyclingKiosk()
        {

            B(navy, -15, .34f, -12, 2.62f, .5f, 4);
            Block(-15, -12, 2.6f, 1, 4);
            for (int j = 0; j < 9; j++) B(0x7d91a3, -15, .84f, -10.4f - j * .41f, 2.31f, .11f, .34f);
            var output = group.AddComponent<ConveyorView>().pickup;
            Slab(ivory, output.x, output.z, 2.18f, 1.94f, .105f);
            Slab(gold, output.x, output.z, 2, 1.76f, .13f);
            for (int side = -1; side <= 1; side += 2)
                Slab(ivory, output.x, output.z + side * .23f, .72f, .18f, .14f, -side * 43);
            UnloadingBay(DropPoint, 0);
        }

        void UnloadingBay(Vector3 point, float yaw)
        {
            var rotation = Quaternion.Euler(0, yaw, 0);
            float x = point.x, z = point.z;
            Slab(ivory, x, z, 2.3f, 1.92f, .102f, yaw);
            Slab(teal, x, z, 2.08f, 1.72f, .12f, yaw);
            for (int j = 0; j < 2; j++)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    var p = point + rotation * P(-.31f + j * .62f, 0, side * .23f);
                    Slab(ivory, p.x, p.z, .68f, .18f, .14f, yaw - side * 43);
                }
            }
        }

        void ParkLoop()
        {
            Slab(lawn, 0, 0, 17.4f, 8.6f, .088f);
            Slab(0xffdb9f, 0, 0, 16.1f, 1.42f, .098f);
            Slab(0xffdb9f, 0, 0, 1.9f, 8.61f, .099f);
            C(paving, 0, .101f, 0, 2.48f, .025f, 2.48f, 20);
            C(ivory, 0, .13f, 0, 1.64f, .3f, 1.66f, 20);
            C(leaf, 0, .43f, 0, 1.51f, .24f, 1.52f, 20);
            Block(0, 0, 2.7f, .8f, 2.7f);
            for (int i = 0; i < 12; i++)
            {
                var f = Quaternion.Euler(0, i * 30, 0) * Vector3.forward * 1.08f;
                Bush(f.x, .65f, f.z, .22f, i % 2 == 0 ? gold : ivory);
            }
            Bush(0, .65f, 0, .68f, leaf);
            foreach (int s in new[] { -1, 1 })
            {
                Fence(5 * s, -4.21f, 18); Fence(5 * s, 4.21f, 18);
                Fence(8.49f * s, 0, 22, true);
                Lamp(5 * s, -3.56f); Lamp(5 * s, 3.56f);
                foreach (int t in new[] { -1, 1 })
                {
                    Tree(6.88f * s, 2.43f * t, .92f);
                    float x = s * 3.3f, z = t * 2.22f;
                    for (int i = -1; i <= 1; i++) B(wood, x, .51f, z + i * .22f, 2.12f, .12f, .19f);
                    B(wood, x, .85f, z + t * .34f, 2.12f, .37f, .12f);
                    foreach (int k in new[] { -1, 1 }) B(dark, x + k * .77f, .1f, z, .12f, .45f, .66f);
                    Block(x, z, 2.12f, 1, .78f);
                }
            }
        }

        void Residential()
        {
            Bake("Ring street", () =>
            {
                Slab(paving, 0, 0, 42, 35, .025f);
                Block(0, 0, 43, .08f, 36); group.GetComponent<BoxCollider>().center = P(0, -.04f, 0);
                Ring(12, 7, 4, 1.52f);
                for (int j = -10; j <= 10; j++) for (int k = -8; k <= -5; k++)
                        Slab((j + k) % 3 == 0 ? 0xffd1aa : 0xfaca9c, 2 * j, 2 * k - .5f, 1.97f, 1.97f, .043f);
                foreach (int s in new[] { -1, 1 })
                {
                    Lamp(14.5f * s, 1.7f); Lamp(14.5f * s, -2.1f);
                    Lamp(8.6f * s, -10); Lamp(8.6f * s, -16);
                    Flowers(6 * s, -10.2f); Flowers(6 * s, -16.22f);
                    Slab(lawn, 8.9f * s, 14, 13.7f, 7.5f);
                    Fence(6.8f * s, 10.42f, 12);
                    Lamp(2.1f * s, 10.45f);
                    for (int i = 0; i < 3; i++) Slab(ivory, 3.15f * s, 11 + i * .68f, 1.45f, .61f, .09f);
                }
            });
            Bake("North cottages", () =>
            {
                foreach (int s in new[] { -1, 1 })
                {
                    House(5.19f * s, 14.75f, s < 0 ? 0xffaf81 : 0xffdc93, s < 0 ? red : navy);
                    House(12.4f * s, 14.75f, s < 0 ? 0xffdf94 : 0x9edac8, s < 0 ? navy : red);
                    Tree(8.78f * s, 12.46f);
                    Flowers(10.6f * s, 10.78f);
                    Tree(s * 15.7f, 9.33f);
                    for (int i = 0; i < 4; i++) Bush((2.4f + i * .53f) * s, .05f, 10.86f, .45f, leaf);
                }
            });
            foreach (int s in new[] { -1, 1 })
            {
                var wing = Bake(s < 0 ? "West villas" : "East villas", () =>
                {
                    House(0, 0, s < 0 ? 0x95cae2 : 0xffde91, s < 0 ? navy : red);
                    House(-7 * s, 0, 0xffcd98, s < 0 ? red : navy);
                    Tree(-3.5f * s, -2.1f);
                }, 18.43f * s, 3.24f);
                wing.transform.localRotation = Quaternion.Euler(0, s * 90, 0);
            }
            Bake("Garden", ParkLoop);
            shift.park = Bake("Open gates", () =>
            {
                foreach (int s in new[] { -1, 1 }) Fence(s * 1.52f, -3.42f, 4, true);
            });
            shift.barrier = Bake("Locked gates", () =>
            {
                foreach (int t in new[] { -1, 1 })
                {
                    for (int j = -6; j <= 6; j++) B(navy, j * .226f, .09f, t * 4.22f, .084f, 1.65f - .07f * Mathf.Abs(j), .12f);
                    B(navy, 0, .7f, t * 4.22f, 3, .17f, .14f);
                    Block(0, t * 4.22f, 3.2f, 2, .2f);
                    foreach (int s in new[] { -1, 1 })
                    {
                        B(0xffdb93, s * 1.55f, 0, t * 4.22f, .48f, 1.58f, .48f);
                        Bush(s * 1.55f, 1.58f, t * 4.22f, .26f, ivory);
                    }
                }
                Barrier(-1.27f, 16, 6);
                B(gold, 0, .64f, -4.38f, .79f, .68f, .24f);
                B(dark, 0, .85f, -4.52f, .14f, .23f, .05f);
            });
            shift.park.SetActive(false);
            Bake("Corner services", () =>
            {
                foreach (int s in new[] { -1, 1 })
                {
                    float x = 16, z = s < 0 ? -12 : -5.78f;
                    B(s < 0 ? 0xffdda2 : 0x649cd2, x, 0, z, 5.3f, 3.12f, 4.21f);
                    Block(x, z, 5.3f, 3.1f, 4.21f);
                    B(s < 0 ? red : navy, x, 3.12f, z, 5.75f, .46f, 4.65f);
                    B(dark, x, .13f, z - 2.12f, 4.27f, 2.3f, .18f);
                    for (int i = -4; i <= 4; i++)
                    {
                        if (s < 0) B(i % 2 == 0 ? teal : ivory, x + i * .6f, 2.36f, z - 2.59f, .6f, .29f, 1.19f);
                        else B(0xced7e3, x, 1.24f + i * .24f, z - 2.25f, 3.93f, .217f, .16f);
                    }
                    if (s < 0) for (int i = -1; i <= 1; i++)
                        {
                            B(blue, x + i * 1.3f, .22f, z - 2.26f, 1.14f, 1.91f, .14f);
                            B(gold, x + i * 1.3f, .88f, z - 2.35f, .84f, .2f, .08f);
                        }
                    else for (int i = -1; i <= 1; i++) B(blue, x + i * 1.35f, 3.58f, z, .9f, .14f, 2.2f);
                }
                Flowers(12.2f, -14.11f); Fence(16.2f, -16.36f, 16);
                B(teal, 0, 0, -10.34f, 4.12f, 2.1f, 2.15f); Block(0, -10.34f, 4.1f, 2, 2.15f);
                B(gold, 0, 2.08f, -10.34f, 4.58f, .36f, 2.63f);
                B(dark, 0, .64f, -11.46f, 2.66f, .94f, .18f);
                B(gold, 0, .55f, -11.64f, 3.1f, .18f, .55f);
                B(leaf, 0, 2.36f, -10.38f, 2.25f, .99f, .32f);
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 120 * Mathf.Deg2Rad;
                    B(ivory, .3f * Mathf.Sin(a), 2.78f + .26f * Mathf.Cos(a), -10.56f, .61f, .16f, .09f, 0, -120 * i);
                }
            });
            shift.sale = SalePoint;
            shift.crusher = DropPoint; shift.gate = P(0, 0, -5);
            Bake("Build pads", PlantYard);
            Bake("Plant shell", () =>
            {
                B(teal, -15, 0, -8, 6, 4.1f, 4); Block(-15, -8, 6, 4, 4);
                B(gold, -15, 4.06f, -8, 6.58f, .51f, 4.62f);
                B(dark, -15, 0, -10.03f, 3.43f, 2.54f, .28f);
                foreach (int s in new[] { -1, 1 }) B(gold, -15 + s * 1.81f, 0, -10.18f, .24f, 2.67f, .25f);
                for (int i = 0; i < 2; i++)
                {
                    C(ivory, -17 + i * 1.34f, 4.55f, -7, .48f, 1.26f, .39f);
                    C(dark, -17 + i * 1.34f, 5.81f, -7, .34f, .02f, .34f);
                    B(blue, -14 + i * 1.15f, 4.57f, -8, .85f, .13f, 2);
                }
            });
            shift.line = Bake("Recycling kiosk", RecyclingKiosk);
            shift.worker = Model("Collector", 0, -16).transform;
            shift.worker.position += Vector3.up * .09f;
            shift.helper = Model("Assistant", -5, -12).transform;
            shift.helper.position += Vector3.up * .09f;
            WasteLoop();
        }

        void WasteLoop()
        {
            shift.plastic = new Transform[40];
            shift.supplies = new Transform[4];
            shift.piles = new GameObject[5];
            int n = 0;
            void BottleAt(float x, float z, Transform parent)
            {
                var item = Model("Plastic", x, z).transform;
                item.name = "Plastic " + (++n); item.localPosition += Vector3.up * .096f;
                item.SetParent(parent, true); shift.plastic[n - 1] = item;
            }
            var first = Obj("First five");
            for (int j = -2; j <= 2; j++) BottleAt(.68f * j, -14 + .07f * j * j, first.transform);
            var spots = new[] { P(-4, 0, -14.75f), P(4, 0, -14.75f), P(-14.6f, 0, 2.43f), P(-3, 0, 9.41f), P(14.58f, 0, 3.4f) };
            for (int i = 0; i < 5; i++)
            {
                var pos = spots[i];
                var pile = Model("Discarded bags", pos.x, pos.z);
                shift.piles[i] = pile;
                int size = new[] { 5, 5, 8, 9, 8 }[i];
                for (int j = 0; j < size; j++)
                {
                    float a = (j % 5 - 2) * .62f, r = .86f + (j / 5) * .44f;
                    BottleAt(pos.x + r * Mathf.Sin(a), pos.z + .26f - r * Mathf.Cos(a), pile.transform);
                }
            }
            for (int i = 0; i < shift.supplies.Length; i++)
            {
                var bin = Bake("Supply bin", () =>
                {
                    const float x = 0, z = 0;
                    B(0x137962, x, .1f, z, 1.92f, 1.12f, 1.03f);
                    B(teal, x, 1.17f, z, 2, .16f, 1.13f);
                    B(dark, x, 1.33f, z, 1.81f, .04f, .94f);
                    B(ivory, x, .46f, z - .53f, .27f, .51f, .04f);
                    Block(x, z, 1.94f, 1.4f, 1.05f);
                    var stock = new GameObject("Stock").transform;
                    stock.SetParent(group.transform, false);
                    stock.localPosition = Vector3.up * 1.36f;
                }, i % 2 == 0 ? -9.8f : 9.8f, i < 2 ? -9.47f : 9.43f);
                shift.supplies[i] = bin.transform.Find("Stock");
            }
        }
        void Link()
        {
            Bake("Canal", () =>
            {
                Slab(lawn, 26, 22, 170, 140, -.06f);
                for (int i = 0; i < 40; i++)
                {
                    float z = -17 + i * 2;
                    if (Mathf.Abs(z) < 3 || Mathf.Abs(z - 44) < 3 || Mathf.Abs(z - 22) < 6) continue;
                    foreach (int s in new[] { -1, 1 })
                    {
                        Bush(26 + s * 2.8f, 0, z, .83f, leaf);
                        Bush(26 + s * 2.49f, 0, z + .89f, .71f, 0x657688);
                    }
                }
                Slab(0x36bcea, 26, 22, 5.4f, 116, -.03f);
                for (int j = 0; j < 3; j++)
                {
                    float z = j * 22;
                    Slab(paving, 26, z, j == 1 ? 43 : 12, 5, .035f);
                    foreach (int s in new[] { -1, 1 }) B(ivory, 26, .07f, z + s * 2.5f, 12, .47f, .25f);
                }
                C(asphalt, 26, .05f, 22, 6, .05f, 6, 32);
                C(ivory, 26, .1f, 22, 3.36f, .14f, 3.36f, 32);
                C(leaf, 26, .24f, 22, 3.13f, .14f, 3.13f, 32);
                for (int j = 0; j < 12; j++)
                {
                    var p = Quaternion.Euler(0, j * 30, 0) * Vector3.forward * 2.17f;
                    Bush(26 + p.x, .38f, 22 + p.z, .51f, j % 2 == 0 ? ivory : gold);
                }
                Tree(26, 22, 1.4f);
                foreach (int x in new[] { 0, 52 })
                {
                    Slab(paving, x, 22, 6, 11, .02f);
                    Slab(asphalt, x, 22, 4, 11, .03f);
                    for (int i = 0; i < 6; i++) Slab(ivory, x, 17.8f + i * 1.7f, .11f, .81f, .05f);
                }
            });
            for (int row = 0; row < 2; row++)
            {

                void DrawOrchard()
                {
                    foreach (int s in new[] { -1, 1 })
                    {
                        for (int i = -8; i <= 8; i++)
                        {
                            if (Mathf.Abs(i) > 1 || (row == 1 && s > 0))
                                Tree(i * 2.58f, s * (19.8f + .52f * Mathf.Sin(i * 7)), .8f + .21f * Mathf.Cos(i * 3));
                        }
                        for (int i = -6; i <= 6; i++) if (Mathf.Abs(i) > 1)
                                Tree(s * 21.95f, i * 2.7f, 1.06f);
                    }
                }
                Bake("Orchard " + row + "0", DrawOrchard, 0, 44 * row);
                Bake("Orchard " + row + "0", DrawOrchard, 52, 44 * row);
            }
        }
    }
}
