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
            Bake("North cottages", NorthCottages);
            foreach (int s in new[] { -1, 1 })
            {
                var wing = Bake(s < 0 ? "West villas" : "East villas", () => Villas(s), 18.43f*s, 3.24f);
                wing.transform.localRotation = Quaternion.Euler(0,s*90,0);
            }
            ResidentialServices();
        }

        void NorthCottages()
        {
                foreach (int s in new[] { -1, 1 })
                {
                    House(5.19f * s, 14.75f, s < 0 ? 0xffaf81 : 0xffdc93, s < 0 ? red : navy);
                    House(12.4f * s, 14.75f, s < 0 ? 0xffdf94 : 0x9edac8, s < 0 ? navy : red);
                    Tree(8.78f * s, 10.97f, .58f);
                    Flowers(10.6f * s, 10.78f);
                    Tree(s * 14.12f, 9.28f, .62f);
                    for (int i = 0; i < 4; i++) Bush((2.4f + i * .53f) * s, .05f, 10.86f, .45f, leaf);
                }
        }

        void Villas(int s)
        {
                    House(0, 0, s < 0 ? 0x95cae2 : 0xffde91, s < 0 ? navy : red);
                    House(-7 * s, 0, 0xffcd98, s < 0 ? red : navy);
                    Tree(-3.5f * s, -4.13f, .64f);
        }

        void CornerServices()
        {
            foreach (int s in new[] { -1, 1 })
            {
                float x = 16, z = s < 0 ? -12 : -5.78f;
                B(s < 0 ? 0xffdda2 : 0x649cd2, x, 0, z, 5.3f, 3.12f, 4.21f);
                Block(x, z, 5.3f, 3.1f, 4.21f);
                if(s<0) RoofFan(x+1.48f,3.58f,z+.66f);
                else BayLights(x,2.62f,z-2.26f,1.63f);
                Cap(s < 0 ? red : navy, x, 3.12f, z, 5.75f, .46f, 4.65f);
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
            Cap(gold, 0, 2.08f, -10.34f, 4.58f, .36f, 2.63f);
            B(dark, 0, .64f, -11.46f, 2.66f, .94f, .18f);
            B(gold, 0, .55f, -11.64f, 3.1f, .18f, .55f);
            ProductBoard(Kiosk.Residential,gold,2.44f,-10.34f);
        }

        void ResidentialServices()
        {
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
            Bake("Corner services", CornerServices);
            shift.sale = SalePoint;
            shift.crusher = DropPoint; shift.gate = P(0, 0, -5);
            Bake("Build pads", PlantYard);
            Bake("Plant shell",PlantShell);
            shift.line = Bake("Recycling kiosk", RecyclingKiosk);
            SpawnCrew();
        }

        void PlantShell()
        {
                B(teal, -15, 0, -8, 6, 4.1f, 4); Block(-15, -8, 6, 4, 4);
                Cap(gold,-15,4.06f,-8,6.58f,.51f,4.62f);
                Cap(teal,-15,4.57f,-8,5.97f,.15f,4.12f);
                RecycleMark(P(-15,4.75f,-8.48f),Quaternion.Euler(90,0,0),1.78f);
                B(dark, -15, 0, -10.03f, 3.43f, 2.54f, .28f);
                foreach (int s in new[] { -1, 1 }) B(gold, -15 + s * 1.81f, 0, -10.18f, .24f, 2.67f, .25f);
                for (int i = 0; i < 2; i++)
                {
                    C(ivory, -17 + i * 1.34f, 4.55f, -7, .48f, 1.26f, .39f);
                    C(navy,-17+i*1.34f,4.57f,-7,.62f,.22f,.54f);
                    C(red,-17+i*1.34f,5.28f,-7,.45f,.17f,.45f);
                    C(steel,-17+i*1.34f,5.59f,-7,.48f,.21f,.48f);
                    C(dark, -17 + i * 1.34f, 5.81f, -7, .34f, .02f, .34f);
                    B(navy,-13.28f+i*.72f,4.72f,-8,.65f,.14f,2);
                    B(blue,-13.28f+i*.72f,4.86f,-8,.51f,.07f,1.82f);
                }
                for(int j=0;j<5;j++) B(0x118779,-17.18f,4.72f,-9.5f+j*.29f,1.1f,.12f,.13f);
                BayLights(-15,2.82f,-10.22f,1.1f);
                Cap(ivory,-15,3.16f,-10.16f,4.28f,.38f,.62f);
                for(int s=-1;s<=1;s+=2){
                    B(navy,-15+s*2.46f,0,-10.04f,1,.42f,.2f);
                    for(int j=-1;j<=1;j++) B(0x158579,-15+s*2.46f+j*.28f,.42f,-10.04f,.12f,3.55f,.16f);
                    B(ivory,-15+s*2.87f,.35f,-10.05f,.15f,3.69f,.19f);
                }
        }

        void SpawnCrew()
        {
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
            LitterLayout.Residential(shift);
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
            Bake("Canal", CanalGround);
            Orchards();
        }

        // The original ground prefab keeps its GUID for existing city scenes.
        void CanalGround()
        {
            Slab(lawn,16,22,180,140,-.06f);
            Tree(19,22,1.1f);
            // Connect the two ring roads all the way to their zebra crossings.
            Slab(paving,0,23,5.9f,29,.051f);
            Slab(ivory,0,23,4.26f,29.2f,.087f);
            Slab(asphalt,0,23,4,29.3f,.092f);
            for(int j=0;j<15;j++) Slab(ivory,0,9.7f+j*1.9f,.115f,.93f,.101f);
            foreach(int side in new[]{-1,1})
            {
                Lamp(side*2.63f,22);
                Flowers(side*3.7f,25.4f,false);
                Flowers(side*3.7f,18.4f,false);
            }
            Slab(ivory,52,24.5f,4.26f,15,.058f);
            Slab(asphalt,52,24.5f,4,15,.077f);
            for(int i=0;i<8;i++) Slab(ivory,52,17.8f+i*1.85f,.11f,.81f,.106f);

            // Decorative trees are outside walkable bounds. No physics objects per tree.
            var rng=new System.Random(147);
            float Roll()=> (float)rng.NextDouble();
            void Grove(float left,float bottom,int columns,int rows,float step)
            {
                for(int j=0;j<rows;j++)
                for(int i=0;i<columns;i++)
                {
                    float x=left+(i+.42f*(j%2))*step+Roll()-.5f;
                    float z=bottom+j*step+Roll()-.5f;
                    float size=.74f+Roll()*.58f;
                    int shade=Roll()<.5f?0x51a949:0x69b73c;
                    C(0x7ab641,x,-.07f,z,2.1f*size,.035f,2.1f*size,7);
                    if (Roll()<.18f)
                    {
                        Bush(x,0,z,size,shade);
                        for(int n=0;n<3;n++) C(n==0?gold:ivory,x+Roll()-.5f,.04f,z-1-Roll(),.15f,.12f,.09f,5);
                        continue;
                    }
                    C(wood,x,0,z,.24f,1.5f*size,.17f,6);
                    C(shade,x,.9f*size,z,.86f*size,1.06f*size,1.6f*size,7);
                    C(shade,x,1.96f*size,z,1.6f*size,.81f*size,1.14f*size,7);
                    C(Roll()<.5f?0x93d742:0x84ce39,x,2.77f*size,z,1.14f*size,.52f*size,.49f*size,7);
                }
            }
            Grove(-52,12,8,15,3.65f);
            Grove(-50,-8,1,6,3.5f);
            Grove(-62,-28,4,11,3.55f);
            Grove(-18,64,13,3,3.45f);
            Grove(25,50,3,5,3.65f);
            Grove(32,29,1,4,3.4f);
            Grove(32,48,1,4,3.4f);
            Grove(-17,22,4,1,3.6f);
            Grove(6,22,3,1,3.5f);
            for(int i=0;i<6;i++)
            {
                Bush(-22.4f,0,40.5f+i*1.36f,.92f,leaf);
                Bush(-47,0,-5.5f+i*1.25f,.8f,leaf);
            }
            Flowers(-20.7f,42.6f,false);
            Flowers(-20.7f,45.4f,false);
            Lamp(-21.1f,44);
        }
        void Orchards()
        {
            for (int row = 0; row < 2; row++)
            {

                Bake("Orchard " + row + "0", () => DrawOrchard(row), 0, 44 * row);
                Bake("Orchard " + row + "0", () => DrawOrchard(row), 52, 44 * row);
            }
        }

        void DrawOrchard(int row)
        {
                    foreach (int s in new[] { -1, 1 })
                    {
                        for (int i = -8; i <= 8; i++)
                        {
                            if (Mathf.Abs(i) > 1 || (row == 1 && s > 0))
                                Tree(i * 2.58f, s * (19.8f + .52f * Mathf.Sin(i * 7)), .8f + .21f * Mathf.Cos(i * 3));
                        }
                        for (int i = -6; i <= 6; i++) if (Mathf.Abs(i) > 1)
                                Tree(s * 22.35f, row==0 && s<0 && i==-6 ? -18.9f : i*2.7f, .78f);
                    }
        }
    }
}
