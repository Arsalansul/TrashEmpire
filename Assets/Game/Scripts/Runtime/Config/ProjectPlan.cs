using UnityEngine;

namespace TrashEmpire
{
    [System.Serializable]
    public sealed class ProjectPlan
    {
        [Min(1)] public int fountainCost = 600, gardenCost = 1800, lightsCost = 3600;
        [Min(1)] public int installment = 300, festivalCost = 1500, festivalTrips = 3;
        [Min(1)] public float musicRadius = 6, previewSize = 7;
        public Vector3 gardenPosition = new(-5,0,48);
        public Vector3 garlandOffset = new(0,0,3.3f);
        public Transform fountain, garden, lights, sunset, lagoon;

        public int Cost(int id) => id switch
        {
            0 => fountainCost, 1 => gardenCost, 2 => lightsCost,
            _ => throw new System.ArgumentOutOfRangeException(nameof(id))
        };
    }
}
