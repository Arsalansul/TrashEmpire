using NUnit.Framework;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TrashEmpire.Tests
{
    public class DeliveryTests
    {
        ShiftModel model;
        Workshop yard;
        DeliveryPlan plan;
        DeliveryState TripState => yard.factory.delivery;

        [SetUp]
        public void Setup()
        {
            var c = AssetDatabase.LoadAssetAtPath<ShiftConfig>("Assets/Game/Configs/Shift.asset");
            plan = c.delivery;
            model = new ShiftModel(40,c,new ProductionLine(c.crusherRecipe));
            model.Restore(new ShiftSnapshot {next=Upgrade.Complete, completed=c.district.quests.Length,street=new bool[40]});
            yard = new Workshop();
        }

        [Test]
        public void LegacySaveKeepsDistrictsAndPartiallyUnloadedCargo()
        {
            var old = new ShiftSnapshot { residents = new ResidentState(), workshop=yard, cash=900 };
            System.Array.Resize(ref old.residents.districts,4);
            old.residents.districts[2].anger = 73;
            TripState.phase = Trip.Unloading;
            TripState.waypoint = 19;
            TripState.loaded = 2;
            old.UpgradeMap(model.Config);
            Assert.AreEqual(5,old.residents.districts.Length);
            Assert.AreEqual(73,old.residents.districts[2].anger);
            Assert.Zero(old.residents.districts[4].anger);
            Assert.AreEqual(plan.Point(plan.route.Length-1),TripState.position);
            Assert.AreEqual(2,TripState.loaded);
            TripState.Unload(plan,model,10);
            Assert.AreEqual(2*model.Config.factory.cratePrice,model.Cash);
            Assert.AreEqual(Trip.Returning,TripState.phase);
            TripState.position = plan.Point(5);
            old.UpgradeMap(model.Config);
            Assert.AreEqual(plan.Point(5),TripState.position);
        }

        [Test]
        public void PressAndDepotAreConnectedThroughSouthGate()
        {
            var c = model.Config;
            var area = c.industry;
            var press = c.playground.origin+c.playground.output;
            var mold = c.factory.moldingPosition+c.factory.intake;
            var gate = area.Guide(press,mold,c);
            Assert.AreEqual(press.x,gate.x,.01f);
            Assert.Less(gate.z,press.z);
            Assert.Greater(gate.z,mold.z);
            Assert.IsTrue(area.Inside(mold,c.playground));
            Assert.IsTrue(area.Inside(plan.boarding,c.playground));
            Assert.Less(Vector3.Distance(plan.boarding,c.factory.moldingPosition+c.factory.output),4);
            Assert.Greater(plan.route.Max(point=>point.x),c.halfWidth);
        }

        [Test]
        public void ProjectsRequireFirstReturnAndPersistPartialFunding()
        {
            var p = model.Config.projects;
            var city = yard.projects;
            model.ContractIncome(p.fountainCost+p.lightsCost+p.gardenCost+2*p.festivalCost);
            Assert.False(city.Fund(model,0,0,true));
            Assert.False(city.Celebrate(model,1,true));
            Assert.True(city.Fund(model,1,0,false));
            city = JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(yard)).projects;
            Assert.AreEqual(p.installment,city.Paid(0));
            for (int i=0;i<3;i++) Assert.True(city.Fund(model,1,i,true));
            Assert.False(city.Fund(model,1,1,true));
            Assert.True(city.Celebrate(model,1,true));
            Assert.AreEqual(p.festivalCost,model.Cash);
            Assert.False(city.Celebrate(model,2,false));
            Assert.AreEqual(1,city.Remaining(p.festivalTrips));
            Assert.True(city.Celebrate(model,1+p.festivalTrips,false));
            Assert.Zero(model.Cash);
        }

        [Test]
        public void PermanentBonusesSurviveReloadAndDamage()
        {
            var p=model.Config.projects;
            var residents=model.Config.residents;
            model.ContractIncome(p.fountainCost+p.gardenCost+p.lightsCost);
            var projects=yard.projects;
            model.Projects=projects;
            projects.Fund(model,1,0,false);
            Assert.AreEqual(1f,model.RecoveryMultiplier);
            for(int i=0;i<ProjectProgress.Total;i++) projects.Fund(model,1,i,true);
            model.Projects=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(yard)).projects;
            model.Residents.districts[1].broken=true;
            Assert.AreEqual(1.25f,model.RecoveryMultiplier);
            Assert.AreEqual(1.2f,model.HelperMultiplier);
            Assert.AreEqual(330,model.DeliveryPrice);
            TripState.phase=Trip.Unloading;
            TripState.loaded=plan.crates;
            TripState.Unload(plan,model,10);
            Assert.AreEqual(plan.crates*model.DeliveryPrice,model.Cash);
            var city=new ResidentState();
            city.districts[0].anger=50;
            city.Advance(residents,1,1,recovery:model.RecoveryMultiplier);
            float expected=50-residents.recoveryPerMinute*1.25f/60;
            Assert.AreEqual(expected,city.districts[0].anger,.001f);
            city.Away(residents,1,1,false,recovery:model.RecoveryMultiplier);
            Assert.AreEqual(2*expected-50,city.districts[0].anger,.001f);
            Assert.AreEqual(1,city.Away(residents,1,75,true,helperSpeed:model.HelperMultiplier));
        }

        void ReachDock(Trip phase)
        {
            for(int i=0;i<plan.route.Length && TripState.phase==phase;i++)
            {
                TripState.position = plan.Point(TripState.waypoint);
                TripState.Arrive(plan,yard,model);
            }
            Assert.AreNotEqual(phase,TripState.phase);
        }

        [Test]
        public void BrokenDockNeverUnloadsEvenWhenFirstCrateIsDue()
        {
            TripState.phase = Trip.Unloading;
            TripState.loaded = plan.crates;
            var dock = model.Residents.districts[3];
            dock.broken = true;
            TripState.Unload(plan,model,60);
            Assert.AreEqual(plan.crates,TripState.loaded);
            Assert.Zero(model.Cash);
            dock.Repair(model.Config.residents);
            TripState.Unload(plan,model,.01f);
            Assert.AreEqual(plan.crates-1,TripState.loaded);
            Assert.AreEqual(model.Config.factory.cratePrice,model.Cash);
        }

        [Test]
        public void LoadFromBothSourcesAndRefusePartialDeparture()
        {
            TripState.Accept(plan,false);
            model.Add(Cargo.Crate);
            yard.factory.crates = 5;
            Assert.IsTrue(TripState.Load(plan,yard.factory,model));
            Assert.AreEqual(0,model.Count);
            Assert.IsFalse(TripState.Depart(plan));
            for(int i=0;i<4;i++) Assert.IsTrue(TripState.Load(plan,yard.factory,model));
            model.Add(Cargo.Crate);
            Assert.IsFalse(TripState.Load(plan,yard.factory,model));
            Assert.AreEqual(1,yard.factory.crates);
            Assert.IsTrue(TripState.Depart(plan));
            Assert.AreEqual(1,model.Count);
            Assert.AreEqual(Cargo.Crate,model.Load);
            Assert.AreEqual(0,model.Cash);
        }

        [Test]
        public void RepeatBackhaulIncludesGoodsWithinFifteenPercent()
        {
            var c = model.Config;
            int freight = plan.crates*c.factory.cratePrice;
            Assert.AreEqual(c.projects.gardenCost,freight+TripState.Bonus(plan));
            TripState.completed = 1;
            TripState.Accept(plan,true);
            float goods = plan.glass*c.trade.sortedGlass +
                (float)plan.cardboard*c.trade.bale/c.playground.inputPerUnit;
            Assert.LessOrEqual(2*TripState.Bonus(plan)+goods,freight*.15f);
            TripState.phase = Trip.Returning;
            TripState.waypoint = 0;
            TripState.position = plan.Point(0);
            TripState.Arrive(plan,yard,model);
            Assert.Zero(model.Cash);
            var saved=JsonUtility.FromJson<DeliveryState>(JsonUtility.ToJson(TripState));
            saved.Accept(plan,true);
            Assert.AreEqual(Trip.Available,saved.phase);
            Assert.AreEqual(plan.repeatBonus,saved.unclaimedBackhaul);
            Assert.False(saved.ClaimBackhaul(saved.completed-1,model));
            Assert.True(saved.ClaimBackhaul(saved.completed,model));
            Assert.False(saved.ClaimBackhaul(saved.completed,model));
            Assert.AreEqual(plan.repeatBonus,model.Cash);
            Assert.AreEqual(plan.glass,yard.factory.pendingGlass);
        }

        [Test]
        public void ResumeMidUnloadingAndPayBackhaulOnce()
        {
            for (int run=0;run<2;run++)
            {
                TripState.Accept(plan,false);
                Assert.AreEqual(run==0,TripState.backhaul);
                yard.factory.crates = 5;
                for(int i=0;i<5;i++) TripState.Load(plan,yard.factory,model);
                Assert.IsTrue(TripState.Depart(plan));
                ReachDock(Trip.Outbound);
                TripState.Unload(plan,model,plan.loadingSeconds*2.1f);
                Assert.AreEqual(3,TripState.loaded);
                var saved = model.Capture();
                saved.workshop = yard;
                saved.street = new bool[40];
                saved = JsonUtility.FromJson<ShiftSnapshot>(JsonUtility.ToJson(saved));
                yard = saved.workshop;
                model.Restore(saved);
                TripState.Unload(plan,model,10);
                TripState.Unload(plan,model,10);
                ReachDock(Trip.Returning);
                TripState.Arrive(plan,yard,model);
                Assert.AreEqual(run==0,TripState.ClaimBackhaul(TripState.completed,model));
                Assert.AreEqual(run==0 ? 1800 : 3300,model.Cash);
                Assert.AreEqual(5,yard.boxes);
                Assert.AreEqual(5,yard.factory.pendingGlass);
                Assert.AreEqual(run+1,TripState.completed);
            }
        }
    }
}
