using System;
using UnityEngine;

namespace TrashEmpire
{
    [Serializable]
    public sealed class ResidentPlan
    {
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
        [Range(0,100)] public float neutralAt = 20, mildAt = 40, highAt = 60, severeAt = 80;
        [Min(0)] public float recoveryPerMinute = 3, mildPerMinute = 1, highPerMinute = 3;

        public float AngerRate(int count)
        {
            float percent = 100f * count / litterSlots;
            if (percent >= severeAt) return angerPerMinute;
            if (percent >= highAt) return highPerMinute;
            if (percent >= mildAt) return mildPerMinute;
            return percent >= neutralAt ? 0 : -recoveryPerMinute;
        }

        [Min(0)] public float angerPerMinute = 5;
        [Range(0,100)] public float amenityReduction = 50;
        [Min(1)] public int carouselCost = 150, festivalRepairCost = 200;
        [Range(0,100)] public float complaints = 40, warning = 70, critical = 100, afterIncident = 50;
        [Min(0)] public float protectionSeconds = 600, cityCooldown = 600;
        [Min(0)] public float markerHeight = 2.5f;
        [Min(1)] public float repairSeconds = 15, repairRadius = 2;
        [Min(1)] public int crusherCost = 100, fountainCost = 150, pressCost = 150, dockCost = 200, factoryCost = 200;
        [Min(1)] public int sweepCost = 50;
        [Header("Return to city")]
        [Min(0)] public float overflowDelay = 60;
        [Min(0)] public float safeMinutes = 30, angerPerHour = 5, maxIncrease = 30;
        [Range(0,100)] public float offlineLimit = 90;
        [Range(1,24)] public int maxHours = 8;
        [Min(1)] public float helperSeconds = 90, reportSeconds = 60;
        [Min(0)] public float returnProtection = 60;

        public int Cost(int area) => area switch
        {
            0 => crusherCost, 1 => fountainCost, 2 => pressCost, 3 => dockCost, _ => factoryCost
        };
    }
}
