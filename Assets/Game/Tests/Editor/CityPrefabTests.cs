using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TrashEmpire.Tests
{
    public class CityPrefabTests
    {
        [Test]
        public void SavedCityUsesSharedPrefabs()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Game/Scenes/City.unity");
            try
            {
                var city = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<CityShift>(true)).Single();
                Assert.IsTrue(PrefabUtility.IsPartOfPrefabAsset(city.bottlePrefab));
                Assert.IsTrue(PrefabUtility.IsPartOfPrefabAsset(city.config.crusherRecipe.product));
                Assert.IsTrue(city.line.GetComponent<ConveyorView>());
                Assert.IsNotEmpty(city.plastic);
                foreach (var bottle in city.plastic)
                    Assert.AreEqual(city.bottlePrefab, PrefabUtility.GetCorrespondingObjectFromSource(bottle));

                Assert.IsTrue(city.piles.All(g => !g.GetComponent<MeshRenderer>().enabled));
                Assert.AreEqual(40, city.plastic.Select(t => t.position).Distinct().Count());
                var parcels = city.marketPiles.SelectMany(section => section.transform.Cast<Transform>()).ToArray();
                Assert.AreEqual(120, parcels.Length);
                Assert.IsTrue(city.marketPiles.All(section => !section.enabled));
                foreach (var parcel in parcels)
                {
                    Assert.AreEqual(.12f,parcel.position.y,.01f);
                    foreach (var other in parcels)
                        if (other != parcel) Assert.Greater(Vector3.Distance(parcel.position, other.position),1.2f);
                }

                Assert.IsNotEmpty(city.supplies);
                Assert.AreEqual(city.supplies.Length, city.supplies.Distinct().Count());
                var stock = PrefabUtility.GetCorrespondingObjectFromSource(city.supplies.First());
                Assert.IsTrue(stock && stock.parent.GetComponent<BoxCollider>());
                foreach (var anchor in city.supplies)
                    Assert.AreEqual(stock, PrefabUtility.GetCorrespondingObjectFromSource(anchor));

                Assert.IsTrue(city.worker.GetComponent<CharacterController>());
                foreach (var actor in new[] { city.worker, city.helper })
                    Assert.IsTrue(PrefabUtility.GetCorrespondingObjectFromSource(actor.GetComponent<CrewMotion>()));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
