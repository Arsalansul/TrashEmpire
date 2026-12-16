using NUnit.Framework;
using UnityEngine;

namespace TrashEmpire.Tests
{
    public class BottleFieldTests
    {
        Transform root;

        [SetUp]
        public void SetUp() => root = new GameObject("Pool test").transform;

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root.gameObject);

        Transform Child()
        {
            var item = new GameObject().transform;
            item.SetParent(root);
            return item;
        }

        [Test]
        public void RepeatedDeliveriesReuseTheOriginalFortyAndOnlyCleanOnce()
        {
            var bins = new[] { Child(), Child(), Child(), Child() };
            var bottles = new Transform[40];
            for (int i = 0; i < bottles.Length; i++) bottles[i] = Child();
            var field = new BottleField(bottles, bins);
            for (int batch = 0; batch < 3; batch++)
            {
                var reserved = field.Reserve(Vector3.zero);
                for (int i = 0; i < 39; i++)
                {
                    var item = field.Nearest(Vector3.zero);
                    Assert.AreNotSame(reserved, item);
                    Assert.AreEqual(batch == 0, field.Take(item));
                    Assert.IsFalse(item.gameObject.activeSelf);
                }
                Assert.IsNull(field.Nearest(Vector3.zero));
                Assert.AreEqual(batch == 0, field.Take(reserved));
                Assert.IsNull(field.Reserved);
                foreach (var bin in bins) Assert.AreEqual(10, bin.childCount);
                foreach (var bottle in bottles)
                {
                    Assert.IsTrue(bottle.gameObject.activeSelf);
                    CollectionAssert.Contains(bins, bottle.parent);
                }
            }
        }

        [Test]
        public void DoubleReturnCannotDuplicateAnItem()
        {
            var item = Child();
            var pool = new ScenePool<Transform>(new[] { item });
            pool.Return(item);
            Assert.Throws<System.InvalidOperationException>(() => pool.Return(item));
            Assert.AreSame(item, pool.Rent(root, Vector3.one));
            Assert.AreEqual(0, pool.Available);
        }
    }
}
