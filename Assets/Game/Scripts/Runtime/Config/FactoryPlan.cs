using UnityEngine;

namespace TrashEmpire
{
    [CreateAssetMenu(menuName = "Trash Empire/Factory")]
    public sealed class FactoryPlan : ScriptableObject
    {
        public float focusLimit = -5;
        public Transform sorter, mold, worker, crate, sortedGlass;
        public Vector3 sortingPosition = new(5,0,-12), moldingPosition = new(-4.55f,0,-13.12f);
        public Vector3 intake = new(1.55f,.12f,-2), output = new(-1.55f,.12f,-2);
        public Vector2[] workerPath = { new(2,-2), new(0,-2.6f), new(0,-5.7f), new(7.8f,-8), new(7.8f,-13.7f) };
        public Vector3 cafeOffset = new(0,0,-1.25f);
        [Min(1)] public int sortingCost = 1500, workerCost = 1200, moldCost = 2000;
        [Min(1)] public int glassPrice = 11, cratePrice = 300, blocksPerCrate = 5;
        [Min(1)] public int capacity = 10, carryLimit = 5, crateGoal = 5;
        [Min(.01f)] public float sortSeconds = .4f, moldSeconds = 6, speed = 4, radius = 1.14f, stackStep = .34f;
    }
}
