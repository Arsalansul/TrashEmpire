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

        [Test]
        public void ClosedAreasAndGraceStaySafe()
        {
            city.Advance(p, 1, p.litterSlots*p.litterSeconds + p.overflowDelay);
            Assert.AreEqual(0, city.districts[0].anger);
            city.Advance(p, 1, 60);
            Assert.AreEqual(p.angerPerMinute, city.districts[0].anger);
            Assert.Zero(city.districts[1].Count);
        }

        [Test]
        public void OneIncidentAndRepairsGiveProtection()
        {
            Assert.True(city.Advance(p, 4, 2000));
            var d = city.districts[0];
            Assert.True(d.broken);
            Assert.False(city.districts[1].broken);
            Assert.False(city.Advance(p, 4, 1));
            d.Repair(p);
            d.anger = p.critical;
            city.cooldown = 0;
            Assert.False(city.Advance(p, 1, 1));
            Assert.False(d.broken);
            Assert.True(city.Advance(p, 1, p.protectionSeconds));
        }

        [Test]
        public void CleanupHasNoRepeatReward()
        {
            var d = city.districts[2];
            d.anger = 70;
            d.litter = 3;
            Assert.True(d.Sweep(p, -1));
            Assert.False(d.Sweep(p, -1));
            Assert.AreEqual(70 - 2*p.reliefPerItem - p.cleanBonus, d.anger);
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
