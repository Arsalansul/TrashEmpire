using UnityEngine;

namespace TrashEmpire
{
    [System.Serializable]
    public sealed class ProjectPlan
    {
        [Min(1)] public int fountainCost = 600, gardenCost = 1800, lightsCost = 3600;
        [Min(1)] public int installment = 300, festivalCost = 1500, festivalTrips = 3;
        [Header("Permanent bonuses (%)")]
        [Range(0,100)] public int recoveryBonus = 25, deliveryBonus = 10, helperBonus = 20;
        [Header("Presentation")]
        [Min(1)] public float musicRadius = 6, previewSize = 7;
        [Header("Opening ceremony")]
        [Min(.1f)] public float approachSeconds = .85f, revealSeconds = 1.35f, applauseSeconds = 1.8f, returnSeconds = .85f;
        [Min(1)] public float closeSize = 4.6f, festivalSize = 5.9f, effectRange = 26;
        [Min(1)] public float rideMultiplier = 1.65f, accelerationSeconds = 2;
        [Min(0)] public int spectators = 5, butterflies = 4, riders = 3;
        [Min(1)] public float lightSpeed = 4, jetSpeed = 3, danceSpeed = 7;
        [Header("Dancing fountain")]
        [Min(.1f)] public float patternSeconds = 4, centerRise = 2.1f, outerRise = 1.35f;
        [Range(0,1)] public float hueSpeed = .12f;
        [Min(1)] public int burstCount = 64, sprayRate = 32, confettiRate = 10;
        public Transform wing, balloons;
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
