using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TrashEmpire.Tests
{
    public class FinaleTests
    {
        ShiftConfig Config => AssetDatabase.LoadAssetAtPath<ShiftConfig>("Assets/Game/Configs/Shift.asset");

        [Test]
        public void TimerContinuesPastParkAndSummarySurvivesReloadOnce()
        {
            var c = Config;
            var m = new ShiftModel(40,c,new ProductionLine(c.crusherRecipe));
            m.Restore(new ShiftSnapshot { street=new bool[40], next=Upgrade.Complete, elapsed=300, fullTimer=true });
            m.AdvanceProduction(60);
            Assert.AreEqual(360,m.Elapsed);
            m.Finish();
            void Reload()
            {
                var data = m.Capture();
                data.street = new bool[40];
                m.Restore(JsonUtility.FromJson<ShiftSnapshot>(JsonUtility.ToJson(data)));
            }
            Reload();
            Assert.IsTrue(m.Finished);
            Assert.IsFalse(m.ResultsSeen);
            m.AcknowledgeResults();
            m.AdvanceProduction(80);
            Reload();
            Assert.AreEqual(360,m.Elapsed);
            Assert.IsTrue(m.ResultsSeen);
            m.Finish();
            Assert.IsTrue(m.ResultsSeen);
        }

        sealed class View : IAssistantView
        {
            public void Pickup() { }
            public void SetLoad(int count,int capacity,Cargo cargo) { }
        }

        int Income(int capacity)
        {
            var root = new GameObject("Economy simulation");
            var c = Object.Instantiate(Config);
            try
            {
                c.assistantCapacity = capacity;
                Transform Point(float x,float z)
                {
                    var point = new GameObject().transform;
                    point.SetParent(root.transform);
                    point.position = new Vector3(x,0,z);
                    return point;
                }
                var sale = Point(0,-12.44f);
                var bins = new[]{Point(-9.8f,-9.47f),Point(9.8f,-9.47f),Point(-9.8f,9.43f),Point(9.8f,9.43f)};
                var street = Point(0,0);
                var field = new BottleField(new[]{street},bins,Point(0,0),root.transform,c);
                field.Take(street);
                field.Tick(c.refillSeconds);
                var m = new ShiftModel(1,c,new ProductionLine(c.crusherRecipe));
                m.Restore(new ShiftSnapshot { street=new bool[1], next=Upgrade.Complete, completed=c.district.quests.Length });
                var actor = Point(0,-12.44f);
                var driver = new AssistantDriver(actor,new View(),field,m,sale.position);
                bool restored = false;
                for(int frame=0;frame<180*60;frame++)
                {
                    field.Tick(1f/60);
                    driver.Tick(1f/60);
                    if (driver.Returning && !restored)
                    {
                        int load = driver.Load;
                        int step = driver.ReturnStep;
                        driver = new AssistantDriver(actor,new View(),field,m,sale.position);
                        driver.Restore(true,load,step);
                        Assert.AreEqual(load,driver.Load);
                        restored = true;
                    }
                }
                Assert.IsTrue(restored);
                Assert.AreEqual(m.Sold*c.salePrice,m.Cash);
                return m.Cash;
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(c);
            }
        }

        [Test]
        public void CompareThreeMinutesOfRestockedBins()
        {
            int single = Income(1);
            int batch = Income(Config.assistantCapacity);
            Debug.Log($"Assistant benchmark: single {single}, batch {batch} in 180s");
            Assert.Greater(batch,single);
        }
    }
}
