using UnityEditor;
using UnityEngine;

namespace TrashEmpire
{
    public partial class DistrictBuilder
    {
        [MenuItem("Trash Empire/Create district plan")]
        static void CreatePlan()
        {
            const string path = Dir + "Configs/Residential.asset";
            if (AssetDatabase.LoadAssetAtPath<DistrictPlan>(path)) return;
            var builder = new DistrictBuilder
            {
                mat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "Art/Materials/Daylight.mat")
            };
            var plan = ScriptableObject.CreateInstance<DistrictPlan>();
            plan.quests = new[]
            {
                new DistrictPlan.Quest { key = "goal.sales", goal = DistrictPlan.Goal.Sales, target = 5 },
                Purchase("task.bag", Upgrade.Backpack),
                Purchase("task.crusher", Upgrade.Crusher, 10),
                Purchase("task.assistant", Upgrade.Assistant, 15),
                new DistrictPlan.Quest { key = "goal.clean", goal = DistrictPlan.Goal.Cleanup, reward = 25 },
                Purchase("task.conveyor", Upgrade.Conveyor),
                Purchase("task.park", Upgrade.Park)
            };
            plan.stages = new[]
            {
                builder.Stage(25, "Restored paths", builder.Paths),
                builder.Stage(50, "Flower beds", builder.Beds),
                builder.Stage(75, "Shopfronts", builder.Facades),
                builder.Stage(100, "Residents", builder.Residents)
            };
            plan.conveyor = builder.Module("Delivery belt", builder.DeliveryBelt);
            AssetDatabase.CreateAsset(plan, path);
            var config = AssetDatabase.LoadAssetAtPath<ShiftConfig>(Dir + "Configs/Shift.asset");
            config.district = plan;
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        static DistrictPlan.Quest Purchase(string key, Upgrade upgrade, int reward = 0) => new()
        {
            goal = DistrictPlan.Goal.Purchase, key = key, upgrade = upgrade, reward = reward
        };

        DistrictPlan.Stage Stage(int percent, string label, System.Action draw) =>
            new() { percent = percent, prefab = Module(label, draw) };

        GameObject Module(string label, System.Action draw)
        {
            string path = PrefabPath(label);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset) return asset;
            group = new GameObject(label);
            try
            {
                draw();
                SaveMesh(label);
                return PrefabUtility.SaveAsPrefabAsset(group, path);
            }
            finally { Object.DestroyImmediate(group); }
        }

        void Paths()
        {
            foreach (int side in new[] { -1, 1 })
            {
                for (int i = 0; i < 9; i++)
                {
                    float x = side * (2.6f + i * .86f);
                    Slab(ivory, x, -14.7f, .78f, .8f, .115f);
                    Slab(ivory, x, 9.55f, .78f, .8f, .115f);
                }
            }
        }

        void Beds()
        {
            foreach (int side in new[] { -1, 1 })
            {
                Flowers(side * 4.4f, -15.85f);
                Flowers(side * 7.3f, -15.85f);
                Flowers(side * 5, 10.6f);
                Flowers(side * 14.4f, 2.4f);
            }
        }

        void Facades()
        {
            foreach (int side in new[] { -1, 1 })
            foreach (float center in new[] { 5.19f, 12.4f })
                for (int i = -3; i <= 3; i++)
                    B(i % 2 == 0 ? ivory : side < 0 ? red : teal, side * center + i * .42f, 2.15f, 11.8f, .42f, .2f, 1.16f);
            for (int i = -4; i <= 4; i++)
                B(i % 2 == 0 ? gold : ivory, 16 + i * .6f, 2.36f, -8.37f, .6f, .29f, 1.19f);
        }

        void Residents()
        {
            void Person(float x, float z, int shirt, int hair)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    B(navy, x + side * .13f, .1f, z, .2f, .51f, .25f);
                    B(dark, x + side * .13f, .1f, z - .06f, .22f, .14f, .32f);
                    B(shirt, x + side * .32f, .64f, z, .17f, .39f, .23f);
                    B(0xffbb85, x + side * .32f, .55f, z, .16f, .16f, .2f);
                    B(dark, x + side * .11f, 1.27f, z - .246f, .055f, .08f, .04f);
                }
                B(shirt, x, .57f, z, .49f, .55f, .37f);
                B(0xffbb85, x, 1.12f, z, .53f, .5f, .48f);
                B(hair, x, 1.5f, z, .6f, .21f, .54f);
                B(hair, x, 1.19f, z + .2f, .57f, .38f, .16f);
            }
            Person(3, -12.8f, red, wood);
            Person(4, -13, blue, dark);
            Person(-5, 9.6f, teal, gold);
            Person(5, 9.6f, red, dark);
            Person(14, -15.5f, gold, wood);
            Person(-14, 1.1f, blue, wood);
        }

        void DeliveryBelt()
        {
            B(navy, -6.8f, .12f, -11.48f, 10.5f, .22f, .82f);
            for (int i = 0; i < 26; i++)
                B(0x90a7b6, -11.8f + .4f * i, .34f, -11.48f, .33f, .07f, .74f);
            foreach (int side in new[] { -1, 1 })
                B(gold, -6.8f, .35f, -11.48f + side * .43f, 10.5f, .12f, .1f);
        }
    }
}
