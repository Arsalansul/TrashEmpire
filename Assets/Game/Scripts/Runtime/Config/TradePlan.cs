using System;
using UnityEngine;

namespace TrashEmpire
{
    public enum Kiosk { Residential, Playground, Market }

    [Serializable]
    public sealed class TradePlan
    {
        [Header("Playground kiosk")]
        [Min(1)] public int cardboard = 5, bale = 22, block = 40;
        [Header("Supermarket kiosk")]
        [Min(1)] public int glass = 8, sortedGlass = 14;
        [Header("Destinations (crates are truck-only)")]
        public Kiosk bottles, flakes;
        public Kiosk boxes = Kiosk.Playground, bales = Kiosk.Playground, blocks = Kiosk.Playground;
        public Kiosk rawGlass = Kiosk.Market, processedGlass = Kiosk.Market;

        public Kiosk? Destination(Cargo cargo) => cargo switch
        {
            Cargo.Bottle => bottles,
            Cargo.Flakes => flakes,
            Cargo.Cardboard => boxes,
            Cargo.Bale => bales,
            Cargo.Block => blocks,
            Cargo.Glass => rawGlass,
            Cargo.SortedGlass => processedGlass,
            _ => null
        };
    }
}
