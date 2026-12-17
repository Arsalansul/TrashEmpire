using UnityEngine;

namespace TrashEmpire
{
    [CreateAssetMenu(menuName = "Trash Empire/Park")]
    public sealed class ParkPlan : ScriptableObject
    {
        public Vector2 halfSize = new(8.49f, 4.21f);
        public Vector2[] paths, terrace;
        public Vector2 valve = new(0, -2.15f);
        public Vector2 recycling = new(3.95f, 1.45f);
        public Transform glass, visitors, water, awning, vacuum, bin;
        [Min(1)] public int glassPrice = 7;
        [Min(1)] public int glassCapacity = 5;
        [Min(.1f)] public float glassDelay = 20, suctionRadius = 3, pullSpeed = 10, valveRadius = .85f;
        [Range(0,1)] public float cafeOpens = .75f;
        public float glassSpacing = .34f, stockHeight = 1.36f, litterHeight = .14f;
    }
}
