using System;
using UnityEngine;

namespace TrashEmpire
{
    internal enum Kiosk { Residential, Playground, Market }

    [Serializable]
    public sealed class TradePlan
    {
        [Header("Playground kiosk")]
        [Min(1)] public int cardboard = 5, bale = 22, block = 40;
        [Header("Supermarket kiosk")]
        [Min(1)] public int glass = 8, sortedGlass = 14;
        [Header("All kiosks (contract price is in Factory)")]
        [Min(1)] public int crate = 240;
    }
}
