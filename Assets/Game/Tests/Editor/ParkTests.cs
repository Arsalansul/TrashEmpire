using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TrashEmpire.Tests
{
    public class ParkTests
    {
        GameObject root;

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        [Test]
        public void ParkJetsMoveWithoutMovingPoolsOrChangingPrefab()
        {
            var config = AssetDatabase.LoadAssetAtPath<ShiftConfig>("Assets/Game/Configs/Shift.asset");
            root = Object.Instantiate(config.park.water.gameObject);
            var filter = root.GetComponent<MeshFilter>();
            var original = filter.sharedMesh;
            var fx = new ProjectEffects(0,root.transform,config.projects);
            var animated = filter.sharedMesh;
            try
            {
                Assert.AreNotSame(original,animated);
                fx.DrawParkJets(0,true);
                var first = animated.vertices;
                fx.DrawParkJets(Mathf.PI/(2*config.projects.jetSpeed),true);
                var second = animated.vertices;
                bool center = false, outer = false;
                var source = original.vertices;
                for (int i=0; i<source.Length; i++)
                {
                    if (source[i].y < 1.8f) Assert.AreEqual(source[i],second[i]);
                    if (Mathf.Abs(first[i].y-second[i].y)<.05f) continue;
                    if (source[i].y > 2) center = true;
                    else outer = true;
                }
                Assert.IsTrue(center);
                Assert.IsTrue(outer);
            }
            finally { Object.DestroyImmediate(animated); }
        }

        [Test]
        public void IlluminatedJetsChangeHeightAndColorThroughTheShow()
        {
            var plan = AssetDatabase.LoadAssetAtPath<ShiftConfig>("Assets/Game/Configs/Shift.asset").projects;
            root = Object.Instantiate(plan.fountain.gameObject);
            var fx = new ProjectEffects(0,root.transform,plan);
            var mesh = root.GetComponent<MeshFilter>().sharedMesh;
            try
            {
                fx.Draw(0,1);
                var colors = mesh.colors;
                var vertices = mesh.vertices;
                for (int i=1; i<=3; i++)
                {
                    fx.Draw(plan.patternSeconds*i,1);
                    CollectionAssert.AreNotEqual(colors,mesh.colors);
                    CollectionAssert.AreNotEqual(vertices,mesh.vertices);
                }
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void RouteUnlocksVacuumThenFountainAndPersistsGlass()
        {
            root = new GameObject("Park test");
            var scene = root.AddComponent<CityShift>();
            scene.worker = new GameObject("Test actor").transform;
            scene.worker.SetParent(root.transform);
            scene.bottlePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Pickups/Plastic.prefab").transform;
            var config = AssetDatabase.LoadAssetAtPath<ShiftConfig>("Assets/Game/Configs/Shift.asset");
            var plan = config.park;
            var model = new ShiftModel(40, config, new ProductionLine(config.crusherRecipe));
            var park = new ParkSession(model, scene, plan);
            Assert.IsFalse(park.Open);
            model.Restore(new ShiftSnapshot { next = Upgrade.Complete, street = new bool[40], completed = config.district.quests.Length });
            park.Refresh();
            Assert.AreEqual(60, park.Total);
            void Move(Vector2 p) => scene.worker.position = new Vector3(p.x, .09f, p.y);
            Move(plan.terrace[0]);
            Assert.AreEqual(plan.terrace[0].x, park.Target().x, .01f);
            Assert.IsTrue(park.TryCollect(1));
            Assert.AreEqual(1, model.Count);
            Assert.AreEqual(1, park.Done);
            Assert.IsFalse(park.Vacuum);
            park.Restore(JsonUtility.FromJson<ParkState>(JsonUtility.ToJson(park.Capture())));
            foreach (var points in new[]{plan.terrace,plan.paths})
            {
                Assert.AreEqual(30, points.Length);
                for (int i = points == plan.terrace ? 1 : 0; i < points.Length; i++)
                {
                    Move(points[i]);
                    Assert.IsTrue(park.TryCollect(1));
                    if (model.Full)
                    {
                        Assert.AreEqual(park.Clean == park.Total ? "park.valve" : "park.unload",park.ObjectiveHint);
                        while (model.Count > 0) model.Sell(false);
                    }
                    Assert.AreEqual(park.Clean == park.Total ? "park.valve" :
                        park.Vacuum ? "park.suck" : "park.walk",park.ObjectiveHint);
                }
                Assert.IsTrue(park.Vacuum);
                park.Restore(JsonUtility.FromJson<ParkState>(JsonUtility.ToJson(park.Capture())));
            }
            Assert.AreEqual(60, park.Clean);
            Assert.IsFalse(park.Running);
            Move(plan.valve);
            park.Tick(.1f);
            Assert.IsTrue(park.Running);
            park.Tick(plan.glassDelay);
            Move(plan.recycling);
            Assert.IsTrue(park.TryCollect(1));
            Assert.IsFalse(model.Deposit());
            Assert.IsTrue(model.Capture().glass);
            var cash = model.Cash;
            model.Sell(false);
            Assert.AreEqual(cash + plan.glassPrice, model.Cash);
            Assert.AreEqual(plan.glassCapacity - 1, park.Capture().glass);
        }
    }
}
