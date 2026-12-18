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
        [Min(1)] public float litterSeconds = 1.5f;
        [Min(0)] public float overflowDelay = 60;
        [Min(0)] public float angerPerMinute = 5, reliefPerItem = 2, cleanBonus = 15;
        [Range(0,100)] public float complaints = 40, warning = 70, critical = 100, afterIncident = 50;
        [Min(0)] public float protectionSeconds = 600, cityCooldown = 600;
        [Min(0)] public float markerHeight = 2.5f;
        [Min(1)] public float repairSeconds = 15, repairRadius = 2;
        [Range(.05f,1)] public float damagedSpeed = .5f;
        [Min(1)] public int crusherCost = 100, fountainCost = 300, pressCost = 200, dockCost = 500;
        [Min(1)] public int sweepCost = 50;
        [Header("Return to city")]
        [Min(0)] public float safeMinutes = 30, angerPerHour = 5, maxIncrease = 30;
        [Range(0,100)] public float offlineLimit = 90;
        [Range(1,24)] public int maxHours = 8;
        [Min(1)] public float helperSeconds = 90, reportSeconds = 60;
        [Min(0)] public float returnProtection = 60;

        public int Cost(int area) => area switch
        {
            0 => crusherCost, 1 => fountainCost, 2 => pressCost, _ => dockCost
        };
    }
}
