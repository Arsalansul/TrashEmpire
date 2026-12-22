using NUnit.Framework;
using UnityEngine;

namespace TrashEmpire.Tests
{
    public class WorldAudioTests
    {
        [Test]
        public void AttenuationIncludesQuietAndFullVolumeZones()
        {
            var loop = new WorldLoop(.6f,2,12);
            Assert.AreEqual(.6f,loop.Gain(1));
            Assert.AreEqual(.3f,loop.Gain(7),.0001f);
            Assert.AreEqual(0,loop.Gain(12));
            Assert.AreEqual(0,loop.Gain(99));
            loop.radius = 0;
            Assert.AreEqual(0,loop.Gain(0));
        }

        [Test]
        public void PanTracksCameraRightAndSoftensAtThePlayer()
        {
            float Pan(Vector3 point) => WorldAudio.Pan(point,Vector3.forward,2,.8f);
            Assert.AreEqual(0,Pan(Vector3.zero));
            Assert.AreEqual(0,Pan(Vector3.right));
            Assert.AreEqual(.4f,Pan(Vector3.forward));
            Assert.AreEqual(-.8f,Pan(Vector3.back*5));
        }
    }
}
