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
            Assert.False(city.marketPiles[0].gameObject.activeInHierarchy);
            Assert.AreEqual(120,market.Total);
            market.Restore(null);
            Assert.AreEqual(0,market.Clean);
            market.Restore(new[]{40,13,0});
            var snapshot = JsonUtility.FromJson<ShiftSnapshot>(JsonUtility.ToJson(
                new ShiftSnapshot { marketCollected = market.Capture() }));
            market.Restore(null);
            market.Restore(null,snapshot.marketCollected);
            Assert.AreEqual(53,market.Clean);
            Assert.IsFalse(city.marketPiles[0].enabled);
            Assert.IsFalse(city.marketPiles[1].enabled);
            Assert.AreEqual(120, snapshot.marketCollected.Length);
            Assert.IsTrue(snapshot.marketCollected[39]);
            Assert.IsFalse(snapshot.marketCollected[40]);
            Assert.IsFalse(city.marketPiles[1].transform.GetChild(27).gameObject.activeSelf);
            Assert.IsTrue(city.marketPiles[1].transform.GetChild(26).gameObject.activeSelf);

            // Pick an interior parcel, not the last object in the old stack.
            model.Restore(new ShiftSnapshot { next=Upgrade.Complete,street=new bool[40] });
            park.Restore(new ParkState { running=true });
            yard.State.installed = c.playground.seats;
            System.Array.Fill(yard.State.cleared, true);
            market.Refresh();
            Assert.True(city.marketPiles[2].gameObject.activeInHierarchy);
            Assert.False(city.marketPiles[0].transform.GetChild(0).gameObject.activeInHierarchy);
            city.marketSale = root.transform;
            var parcel = city.marketPiles[2].transform.GetChild(7);
            city.worker.position = parcel.position = Vector3.forward * c.marketTarget;
            Assert.True(market.Tick(1));
            Assert.AreEqual(54, market.Clean);
            var saved = market.Capture();
            market.Restore(null);
            market.Restore(null, saved);
            Assert.False(parcel.gameObject.activeSelf);
            Assert.True(city.marketPiles[2].transform.GetChild(8).gameObject.activeSelf);
            Assert.AreEqual(54,market.Clean);
        }
    }
}
