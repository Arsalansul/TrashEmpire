using NUnit.Framework;
using UnityEditor;

namespace TrashEmpire.Tests
{
    public class FeedbackTests
    {
        PlaygroundPlan Plan => AssetDatabase.LoadAssetAtPath<PlaygroundPlan>("Assets/Game/Configs/Playground.asset");

        [Test]
        public void PressReportsMaterialInTheMachineAndRemainingBales()
        {
            var p = Plan;
            var w = new Workshop { boxes=10 };
            w.Tick(p,p.pressSeconds*.5f);
            var first = StationStatus.Press(w,p,Cargo.Bottle);
            Assert.AreEqual(Recipe.Paper,first.Kind);
            Assert.AreEqual(10,first.Input);
            Assert.AreEqual(2,first.Required);
            Assert.AreEqual(.5f,first.Progress,.001f);
            w.Tick(p,p.pressSeconds*4.5f);
            var ready = StationStatus.Press(w,p,Cargo.Bottle);
            Assert.AreEqual(0,ready.Input);
            Assert.AreEqual(5,ready.Output);
            Assert.AreEqual(0,ready.Progress);
        }

        [Test]
        public void ChangingCargoCannotChangeActivePressRecipe()
        {
            var p = Plan;
            var w = new Workshop { flakes=2,boxes=4 };
            w.Tick(p,p.pressSeconds*.5f);
            Assert.AreEqual(Recipe.Blocks,StationStatus.Press(w,p,Cargo.Cardboard).Kind);
            w.Tick(p,p.pressSeconds);
            Assert.AreEqual(Recipe.Paper,StationStatus.Press(w,p,Cargo.Block).Kind);
            Assert.AreEqual(1,w.blocks);
        }
    }
}
