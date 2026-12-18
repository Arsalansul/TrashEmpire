using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TrashEmpire.Tests
{
    public class MarketTests
    {
        GameObject root;

        [TearDown]
        public void Cleanup() { if (root) Object.DestroyImmediate(root); }

        [Test]
        public void MarketRequiresCarouselAndRestoresIndividualPassages()
        {
            root = new GameObject("Market test");
            var city = root.AddComponent<CityShift>();
            city.worker = new GameObject("Actor").transform;
            city.worker.SetParent(root.transform);
            city.bottlePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Pickups/Plastic.prefab").transform;
            var c = AssetDatabase.LoadAssetAtPath<ShiftConfig>("Assets/Game/Configs/Shift.asset");
            var model = new ShiftModel(40,c,new ProductionLine(c.crusherRecipe));
            var park = new ParkSession(model,city,c.park);
            var yard = new Playground(c.playground,park,model,city);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Pickups/Market stack.prefab");
            city.marketPiles = new BoxCollider[3];
            for(int i=0;i<3;i++)
                city.marketPiles[i] = Object.Instantiate(prefab,root.transform).GetComponent<BoxCollider>();
            var market = new MarketSession(city,model,yard);
            Assert.IsFalse(market.Open);
            Assert.AreEqual(120,market.Total);
            market.Restore(null);
            Assert.AreEqual(0,market.Clean);
            market.Restore(new[]{40,13,0});
            var snapshot = JsonUtility.FromJson<ShiftSnapshot>(JsonUtility.ToJson(
                new ShiftSnapshot { marketRemoved = market.Capture() }));
            market.Restore(null);
            market.Restore(snapshot.marketRemoved);
            Assert.AreEqual(53,market.Clean);
            Assert.IsFalse(city.marketPiles[0].enabled);
            Assert.IsTrue(city.marketPiles[1].enabled);
            Assert.AreEqual(27, market.Left(1));
            Assert.AreEqual(40, market.Left(2));
            Assert.IsFalse(city.marketPiles[1].transform.GetChild(27).gameObject.activeSelf);
            Assert.IsTrue(city.marketPiles[1].transform.GetChild(26).gameObject.activeSelf);
        }
    }
}
