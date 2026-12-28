using NUnit.Framework;
using UnityEngine;

namespace TrashEmpire.Tests
{
    public class ResidentTests
    {
        ResidentPlan p;
        ResidentState city;

        [SetUp]
        public void Setup()
        {
            p = new ResidentPlan { litterSeconds = 60, litterSlots = 6 };
            city = new ResidentState();
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void AmenityHalvesOnlyLocalGrowthIncludingOffline(int area)
        {
            int mask=1<<area;
            var d=city.districts[area];
            d.litter=city.districts[0].litter=63;
            city.Advance(p,4,60,amenities:mask);
            Assert.AreEqual(3.75f,d.anger,.001f);
            Assert.AreEqual(7.5f,city.districts[0].anger,.001f);
            p.safeMinutes=0;
            city.Away(p,4,3600,false,amenities:mask);
            Assert.AreEqual(6.25f,d.anger,.001f);
            Assert.AreEqual(12.5f,city.districts[0].anger,.001f);
            d.Sweep(-1);
            city.Advance(p,4,60,amenities:mask);
            Assert.AreEqual(3.25f,d.anger,.001f);
            d.litter=63;
            d.anger=100;
            Assert.True(city.Advance(p,4,p.returnProtection+1,amenities:mask));
            Assert.False(city.HasBonus(area,mask));
            d.anger=0;
            city.Advance(p,4,60,amenities:mask);
            Assert.AreEqual(7.5f,d.anger,.001f);
            d.Repair(p);
            Assert.True(city.HasBonus(area,mask));
        }

        [TestCase(2)]
        [TestCase(3)]
        public void IncidentAlternatesTargetsAcrossSaveAndRepair(int area)
        {
            int mask=1<<area;
            var d=city.districts[area];
            d.litter=63;
            d.anger=100;
            Assert.True(city.Advance(p,area+1,1,amenities:mask));
            city=JsonUtility.FromJson<ResidentState>(JsonUtility.ToJson(city));
            d=city.districts[area];
            Assert.True(d.AmenityDown);
            Assert.False(d.EnterpriseDown);
            d.Repair(p);
            d.anger=100;
            Assert.True(city.Advance(p,area+1,p.protectionSeconds,amenities:mask));
            Assert.True(d.EnterpriseDown);
            Assert.True(city.HasBonus(area,mask));
        }

        [TestCase(0,-3)]
        [TestCase(15,-3)]
        [TestCase(20,-1.5f)]
        [TestCase(35,-1.5f)]
        [TestCase(40,1)]
        [TestCase(55,1)]
        [TestCase(60,3)]
        [TestCase(75,3)]
        [TestCase(80,5)]
        [TestCase(100,5)]
        public void ActiveRateUsesLowerInclusiveThresholds(int percent, float expected)
        {
            p.litterSlots = 20;
            int count = percent / 5;
            var d = city.districts[0];
            d.litter = (1 << count) - 1;
            d.anger = 50;
            city.Advance(p,1,60);
            Assert.AreEqual(50 + expected,d.anger);
            Assert.Zero(city.districts[1].Count);
        }

        [Test]
        public void SpawnIntervalsAreIntegratedBeforeAndAfterCleanup()
        {
            p.litterSlots = 18;
            p.litterSeconds = 5;
            var d = city.districts[0];
            city.Advance(p,1,40);
            Assert.Zero(d.anger);
            city.Advance(p,1,50);
            // 15 seconds at +1, 20 at +3, then 15 at +5.
            Assert.AreEqual(3.75f,d.anger,.001f);
            d.Sweep(1);
            Assert.AreEqual(3.75f,d.anger,.001f);
            city.Advance(p,1,3);
            Assert.AreEqual(4.125f,d.anger,.001f);
        }

        [Test]
        public void SimultaneousIncidentsAndLocalRepairProtection()
        {
            Assert.True(city.Advance(p, 4, 2000));
            var d = city.districts[0];
            Assert.True(d.broken);
            Assert.True(city.districts[1].broken);
            Assert.False(city.Advance(p, 4, 1));
            d.Repair(p);
            d.anger = p.critical;
            Assert.False(city.Advance(p, 1, 1));
            Assert.False(d.broken);
            Assert.True(city.Advance(p, 1, p.protectionSeconds));
        }

        [Test]
        public void LegacyBrokenFacilityStartsWithFullRepairWindow()
        {
            var d=JsonUtility.FromJson<Neighborhood>(@"{""broken"":true,""anger"":50}");
            city.districts[0]=d;
            city.Away(p,1,28800,false);
            Assert.True(d.EnterpriseDown);
            Assert.Zero(d.brokenSeconds);
            Assert.False(d.ruined);
            city.Advance(p,1,p.returnProtection+p.collapseSeconds-1);
            Assert.False(d.ruined);
            city.Advance(p,1,1);
            Assert.True(d.ruined);
        }

        [Test]
        public void PressureCrossesBandsAndRuinOnlyAdvancesDuringPlay()
        {
            var d=city.districts[0];
            d.litter=63;
            city.Advance(p,1,400+360+240);
            Assert.AreEqual(90,d.anger,.001f);
            Assert.True(city.Advance(p,1,241));
            Assert.AreEqual(60,d.anger);
            city.Advance(p,1,p.collapseSeconds-1);
            city.Away(p,1,28800,false);
            city=JsonUtility.FromJson<ResidentState>(JsonUtility.ToJson(city));
            d=city.districts[0];
            city.Advance(p,1,p.returnProtection);
            Assert.False(d.ruined);
            city.Advance(p,1,1);
            Assert.True(d.ruined);
            d.Repair(p);
            Assert.False(d.ruined);
            Assert.Zero(d.brokenSeconds);
        }

        [Test]
        public void RecoveryIntegratesAcrossBothThresholdsAndKeepsOfflineRate()
        {
            p.litterSeconds=3600;
            var d=city.districts[0];
            d.anger=92;
            city.Advance(p,1,420);
            Assert.AreEqual(47,d.anger,.001f);
            d.anger=92;
            city.Advance(p,1,30,recovery:1.25f);
            Assert.AreEqual(84.5f,d.anger,.001f);
            city.Away(p,1,60,false,recovery:1.25f);
            Assert.AreEqual(80.75f,d.anger,.001f);
            d.litter=3;
            city.Away(p,1,60,false,recovery:1.25f);
            Assert.AreEqual(80.75f,d.anger,.001f);
        }

        [Test]
        public void FullSweepRelievesSixPointsBeforeGrowthResumes()
        {
            p.litterSlots=18;
            p.litterSeconds=5;
            var d=city.districts[0];
            d.anger=95;
            d.litter=(1<<18)-1;
            d.Sweep(-1);
            Assert.AreEqual(95,d.anger);
            city.Advance(p,1,40);
            Assert.AreEqual(89,d.anger,.001f);
            city.Advance(p,1,1);
            Assert.Greater(d.anger,89);
        }

        [Test]
        public void FullCleanupOnlyChangesRateOverTime()
        {
            var d = city.districts[2];
            d.anger = 70;
            d.litter = 3;
            Assert.True(d.Sweep(-1));
            Assert.False(d.Sweep(-1));
            Assert.AreEqual(70, d.anger);
            city.Advance(p, 3, 30);
            Assert.AreEqual(67f, d.anger);
        }

        [Test]
        public void MissingClockRollbackAndDuplicateEntryGiveNothing()
        {
            Assert.Zero(city.Elapsed(p, 1000));
            Assert.Zero(city.Elapsed(p, 500));
            Assert.Zero(city.Elapsed(p, 1000));
            Assert.AreEqual(p.maxHours*3600,city.Elapsed(p, 100000));
            var copy = JsonUtility.FromJson<ResidentState>(JsonUtility.ToJson(city));
            Assert.Zero(copy.Elapsed(p, 100000));
        }

        [Test]
        public void AwayIsBoundedAndCannotBreakOrHeal()
        {
            city.Away(p, 3, 1800, false);
            Assert.Zero(city.districts[0].anger);
            city.districts[1].anger = 80;
            city.districts[2].anger = 97;
            city.Away(p, 3, p.maxHours*3600, false);
            Assert.AreEqual(p.maxIncrease, city.districts[0].anger);
            Assert.AreEqual(p.offlineLimit, city.districts[1].anger);
            Assert.AreEqual(97, city.districts[2].anger);
            Assert.False(city.districts[1].broken);
            Assert.Zero(city.districts[3].Count);
        }

        [Test]
        public void PatrolsCannotEraseExistingComplaints()
        {
            city.districts[0].anger = 50;
            city.Away(p, 4, 14400, true);
            Assert.Greater(city.districts[0].anger, 50);
            Assert.False(city.districts[0].broken);
        }

        [Test]
        public void WorkerOnlySellsSpawnedLitterAndKeepsPartialTime()
        {
            Assert.Zero(city.Away(p, 1, 50, true));
            Assert.AreEqual(1, city.Away(p, 1, 40, true));
            Assert.Zero(city.districts[0].Count);
            Assert.Zero(city.Away(p, 1, 0, true));
        }
    }
}
