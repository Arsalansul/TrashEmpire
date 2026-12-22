using UnityEngine;

namespace TrashEmpire
{
    [CreateAssetMenu(menuName = "Trash Empire/Playground")]
    public sealed class PlaygroundPlan : ScriptableObject
    {
        public Vector3 origin = new(-35, 0, -2.3f);
        public Vector3 press = new(6,0,-4), intake = new(8.6f,0,-4), output = new(3.65f,0,-4);
        public Vector3 sale = new(7,0,4), repair = new(1.25f,0,-2.4f), carousel = new(-1,0,0);
        public Vector3 supply = new(9,0,5.6f);
        public Vector2 halfSize = new(11,8);
        [Header("Residential entrance")]
        public Transform entrance;
        [Min(.1f)] public float barrierWidth = 3.3f, bridgeWidth = 2.55f, freightWidth = 5;
        public float freightZ;
        [Min(0)] public float barrierInset = .8f, signRange = 5f, signHeight = 4.2f;
        [Min(0)] public float previewRange = 10f, previewOffset = 2.5f;
        [Min(.01f)] public float liftSeconds = .65f;
        public Vector2[] litter;
        public Vector3[] truckRoute;
        public Transform ground, ride, seat, pressView, loader, gate, cardboard, block, bale, bin, slide, swing, kiosk;
        [Min(1)] public int boxesPerSlot = 2;
        [Min(1)] public int pileSize=10, seats=5, pressCost=750, loaderCost=1000;
        [Min(1)] public int boxPrice=4, blockPrice=35, balePrice=18, inputPerUnit=2, truckCapacity=5;
        [Min(.01f)] public float pressSeconds=1, truckSpeed=7, refill=30, radius=1.25f, turnSpeed=32;
        [Min(1)] public int stackHeight = 5, baleColumns = 2;
        public Vector3 bundleSpacing = new(.84f, .32f, .76f);
        public float passageHalfWidth=1.5f, seatRadius=1.84f, floor=.125f;
    }
}
