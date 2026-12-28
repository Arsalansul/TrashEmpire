using UnityEngine;

namespace TrashEmpire
{
    [CreateAssetMenu(menuName = "Trash Empire/Factory")]
    public sealed class FactoryPlan : ScriptableObject
    {
        [Min(1)] public int porterCost=1800, porterBatch=5;
        [Min(.1f)] public float porterSpeed=4.5f, porterHandling=.45f;
        public bool routeBottles=true, routeCardboard=true;
        public float focusLimit = -5;
        public Transform sorter, mold, worker, crate, sortedGlass;
        public Vector3 sortingPosition = new(-26.9f,0,-15), moldingPosition = new(-34,0,-15);
        public Vector3 intake = new(1.55f,.12f,-2), output = new(-1.55f,.12f,-2);
        public Vector2[] workerPath = { new(2,-2), new(0,-2.6f), new(0,-5.7f), new(-2,-16.65f), new(-19,-16.65f), new(-24,-16.65f) };
        public Vector3 cafeOffset = new(0,0,-1.25f);
        [Min(1)] public int sortingCost = 1250, workerCost = 900, moldCost = 1800;
        [Min(1)] public int glassPrice = 11, cratePrice = 300, blocksPerCrate = 5;
        [Min(1)] public int dispatchAt=15, dispatchBatch=5;
        [Min(0)] public int sortedReserve = 5;
        public int SortedCapacity => capacity + sortedReserve;
        [Min(1)] public int capacity = 10, carryLimit = 5, crateGoal = 5;
        [Min(.01f)] public float sortSeconds = .4f, moldSeconds = 6, speed = 4, radius = 1.14f, stackStep = .34f;
    }
}
