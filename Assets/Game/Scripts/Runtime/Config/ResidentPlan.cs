using System;
using UnityEngine;

namespace TrashEmpire
{
    [Serializable]
    public sealed class ResidentPlan
    {
        public RequestPlan requests=new();
        [Header("District upkeep")]
        [Min(0)] public float tutorialSeconds = 600;
        [Range(1, 24)] public int litterSlots = 18;
        public Cargo[] litterCycle = { Cargo.Bottle, Cargo.Cardboard, Cargo.Glass, Cargo.Bottle, Cargo.Bottle, Cargo.Bottle };
        public Cargo Kind(int slot)
        {
            if (litterCycle == null || litterCycle.Length == 0) return Cargo.Bottle;
            var kind = litterCycle[slot % litterCycle.Length];
            return kind is Cargo.Glass or Cargo.Cardboard ? kind : Cargo.Bottle;
        }
        [Min(1)] public float litterSeconds = 5f;
        [Header("Active play - litter percentage thresholds")]
        [UnityEngine.Serialization.FormerlySerializedAs("neutralAt")]
        [Range(0,100)] public float partialRecoveryAt = 20;
        [Range(0,100)] public float mildAt = 40, highAt = 60, severeAt = 80;
        [Min(0)] public float recoveryPerMinute = 3, mildPerMinute = 1, highPerMinute = 3;

        [Range(0,1)] public float partialRecoveryFactor=.5f;
        [Min(.01f)] public float middleRecovery=2, criticalRecovery=4;

        public float AngerRate(int count,bool activePlay=true)
        {
            float percent = 100f * count / litterSlots;
            if (percent >= severeAt) return angerPerMinute;
            if (percent >= highAt) return highPerMinute;
            if (percent >= mildAt) return mildPerMinute;
            if (percent < partialRecoveryAt) return -recoveryPerMinute;
            return activePlay ? -recoveryPerMinute*partialRecoveryFactor : 0;
        }

        [Min(0)] public float angerPerMinute = 5;
        [Range(0,100)] public float amenityReduction = 50;
        [Header("Pressure and damage")]
        [Range(0,100)] public float earlyUntil=50;
        [Min(.01f)] public float earlyRate=1.5f, middleRate=1, lateRate=.5f;
        [Min(1)] public int carouselCost = 600, festivalRepairCost = 750;
        [Min(1)] public float smokeSeconds=600, collapseSeconds=900, rebuildSeconds=90;
        [Min(1)] public int rebuildMultiplier=5;
        [Min(.1f)] public float alertSeconds=8;
        [Min(.1f)] public float pulseSeconds=1.2f, smokeCycle=2;
        [Range(0,100)] public float complaints = 40, warning = 80, critical = 100, afterIncident = 60;
        [Min(0)] public float protectionSeconds = 600;
        [Min(0)] public float markerHeight = 2.5f;
        [Min(1)] public float repairSeconds = 15, repairRadius = 2;
        [Min(1)] public int crusherCost = 300, fountainCost = 450, pressCost = 600, dockCost = 900, factoryCost = 1200;
        [Header("Return to city")]
        [Min(0)] public float overflowDelay = 60;
        [Min(0)] public float safeMinutes = 30, angerPerHour = 5, maxIncrease = 30;
        [Range(0,100)] public float offlineLimit = 95;
        [Range(1,24)] public int maxHours = 8;
        [Min(1)] public float helperSeconds = 90, reportSeconds = 60;
        [Min(0)] public float returnProtection = 60;

        public int Cost(int area) => area switch
        {
            0 => crusherCost, 1 => fountainCost, 2 => pressCost, 3 => dockCost, _ => factoryCost
        };
    }
}
