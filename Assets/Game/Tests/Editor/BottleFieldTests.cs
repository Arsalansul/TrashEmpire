using NUnit.Framework;
using UnityEngine;

namespace TrashEmpire.Tests
{
    public class BottleFieldTests
    {
        Transform root, street, a, b;
        ShiftConfig config;
        BottleField field;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Pool test").transform;
            config = ScriptableObject.CreateInstance<ShiftConfig>();
            config.refillSeconds = 5;
            config.bottlesPerBin = 3;
            street = Child();
            a = Child();
            b = Child();
            field = new BottleField(new[] { street }, new[] { a, b }, street, root, config);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root.gameObject);
            Object.DestroyImmediate(config);
        }

        Transform Child()
        {
            var item = new GameObject().transform;
            item.SetParent(root);
            return item;
        }

        [Test]
        public void ReloadPreservesStreetAndIndependentBinTimers()
        {
            field.Take(street);
            field.Tick(5);
            field.Take(a.GetChild(0));
            field.Tick(2);
            field.Take(b.GetChild(0));
            var data = new ShiftSnapshot();
            field.Capture(data);
            var x = Child();
            var y = Child();
            var other = Child();
            var copy = new BottleField(new[] { other }, new[] { x, y }, other, root, config);
            Assert.IsTrue(copy.Compatible(data));
            copy.Restore(data);
            Assert.IsNull(copy.Nearest(Vector3.zero, streetOnly: true));
            copy.Tick(3);
            Assert.AreEqual(3, x.childCount);
            Assert.AreEqual(2, y.childCount);
        }

        [Test]
        public void DeliveriesStartBeforeCleanupAndDoNotCountAsLitter()
        {
            field.Tick(4);
            Assert.AreEqual(0, a.childCount);
            field.Tick(1);
            Assert.AreEqual(3, a.childCount);
            Assert.AreEqual(3, b.childCount);
            Assert.IsFalse(field.Take(a.GetChild(0)));
            Assert.IsTrue(field.Take(street));
            Assert.AreEqual(2, a.childCount);
            Assert.IsNull(field.Nearest(Vector3.zero, streetOnly: true));
        }

        [Test]
        public void PartialBinsRefillOnIndependentClocksWithoutResettingOnNextPickup()
        {
            field.Tick(5);
            field.Take(a.GetChild(0));
            field.Tick(2);
            field.Take(a.GetChild(0));
            field.Take(b.GetChild(0));
            field.Tick(3);
            Assert.AreEqual(3, a.childCount);
            Assert.AreEqual(2, b.childCount);
            field.Tick(2);
            Assert.AreEqual(3, b.childCount);
            field.Tick(100);
            Assert.AreEqual(3, a.childCount);
            Assert.AreEqual(3, b.childCount);
        }

        [Test]
        public void OnlyResidentsCanTakeShelfStockAndPoolIsReused()
        {
            field.Tick(5);
            var all = root.GetComponentsInChildren<Transform>(true);
            var reserved = field.Reserve(Vector3.zero);
            Assert.AreSame(street,reserved);
            for (int batch=0; batch<3; batch++)
            {
                Assert.AreSame(reserved,field.Nearest(Vector3.zero));
                Assert.False(field.Shop(Vector3.right*10,1,out _));
                for (int i=0; i<6; i++) Assert.True(field.Shop(Vector3.zero,1,out _));
                Assert.False(field.Shop(Vector3.zero,1,out _));
                field.Tick(5);
                Assert.AreSame(reserved,field.Reserved);
                CollectionAssert.AreEquivalent(all,root.GetComponentsInChildren<Transform>(true));
            }
            field.Take(street);
            Assert.IsNull(field.Reserve(Vector3.zero));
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
