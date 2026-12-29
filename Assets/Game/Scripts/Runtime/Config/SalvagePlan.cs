using UnityEngine;

namespace TrashEmpire
{
    [System.Serializable]
    public sealed class SalvagePlan
    {
        public Vector2 salvageCenter = new(52,44), airportCenter = new(52,0);
        public Vector2 salvageHalf = new(15,12), airportHalf = new(17,17);
        public float gateX = 30, passage = 1.6f, margin=.6f, reach=2.4f;
        [Min(1)] public int trips=3, admission=5000, flightsCost=24000, requiredCars=3;
        [Min(1)] public int tireReward=200, metalReward=600, frameReward=450, aircraftReward=8000;
        [Min(1)] public int restorationCost=3500, rareInterval=3;
        [Min(1)] public int aircraftContractReward=2400, legacyContractReward=4000;
        public float spacing=7;
        [Header("Scrapyard animation")]
        [Min(1)] public int haulerCost=3000;
        [Min(.1f)] public float haulerSpeed=10, haulerUnloadSeconds=.65f;
        [Min(.1f)] public float stripSeconds=1.15f, pressSeconds=1.65f, meltSeconds=1.9f;
        [Min(.1f)] public float ramStroke=1.24f, liftHeight=1.5f, processWidth=2.2f;
        [Min(0)] public int sparks=15, smokePuffs=6;
        [Min(.1f)] public float sparkRadius=1.65f, smokeRise=3.1f, smokeSeconds=2.2f;
        [Header("Tow service")]
        [Min(.1f)] public float towTurnSpeed=210, towSpeed=7, unloadSeconds=1.25f, towDistance=4.35f, bayClearance=2.35f;
        public float towLane=-4.2f, turnX=-12f, pickupX=-19f;
        public GameObject ram, spark, smoke;
        [Header("Airport operations")]
        [Min(.1f)] public float dismantleSeconds=1.65f, handoverSeconds=.85f, freightSpeed=7, hoistSeconds=.77f;
        public Vector2 freightBay=new(8,-6.2f), hangarDoor=new(12,-1.6f);
        public float freightLane=-8.4f;
        public GameObject electronics, airportTug, servicePlane, propeller, runwayLights, beacon;
        [Header("First departure")]
        [Min(.1f)] public float rollSeconds=3.2f, climbSeconds=2.3f, cameraSeconds=1, runwayZoom=10;
        public float runwayX=-12.8f, startZ=-12, liftZ=2, climbHeight=8;
        [Min(0)] public float propellerRpm=720, beaconRpm=42, repeatFlightSeconds=50;
        public Vector3 SectionPoint(int part)=>part switch {
            0=>Air(-10,-2),1=>Air(8,-2),2=>Air(-1,-10.8f),
            3=>Air(-1,10),4=>Air(-1,-6),_=>Air(-1,-1)
        };
        public GameObject tires, compacted, ingots;
        public Vector3 carryOffset=new(0,.4f,.8f);
        [Min(.1f)] public float carryWidth=1.35f;
        public Vector3 Yard(float x,float z) => new(salvageCenter.x+x,0,salvageCenter.y+z);
        public Vector3 Air(float x,float z) => new(airportCenter.x+x,0,airportCenter.y+z);

        public bool Inside(Vector3 p) => p.x>gateX;
        public float YardEdge => salvageCenter.y-salvageHalf.y;
        public float AirEdge => airportCenter.y+airportHalf.y;
        public bool AtAirport(Vector3 p) => Inside(p) && p.z<=AirEdge;
        public Vector3 Entry => new(gateX,0,salvageCenter.y);
        public Vector3 YardDoor => Yard(0,-salvageHalf.y+passage);
        public Vector3 AirDoor => Air(0,airportHalf.y-passage);

        public Vector3 Move(Vector3 p,Vector3 d,bool airport)
        {
            float west=salvageCenter.x-salvageHalf.x;
            if (p.z>=YardEdge && (p.x<west || d.x<west))
            {
                if (Mathf.Abs(p.z-Entry.z)>passage) d.x=west;
                else
                {
                    d.z=Mathf.Clamp(d.z,Entry.z-passage,Entry.z+passage);
                    d.x=Mathf.Max(gateX-.1f,d.x);
                    return d;
                }
            }
            // A carried aircraft section must be delivered before leaving the airport.
            bool air=p.z<=AirEdge;
            if (airport && (p.z<YardEdge && p.z>AirEdge || d.z<YardEdge && d.z>AirEdge)
                && Mathf.Abs(p.x-salvageCenter.x)<=passage)
            {
                d.x=Mathf.Clamp(d.x,salvageCenter.x-passage,salvageCenter.x+passage);
                return d;
            }
            var center=air?airportCenter:salvageCenter;
            var extent=air?airportHalf:salvageHalf;
            d.x=Mathf.Clamp(d.x,center.x-extent.x,center.x+extent.x-margin);
            d.z=Mathf.Clamp(d.z,center.y-extent.y,center.y+extent.y);
            return d;
        }

        public Vector3 RelocateLegacy(Vector3 position)
        {
            if (position.x>=-46) return position;
            var point=position.z>0 ? Air(position.x+64,Mathf.Clamp(position.z-21,-airportHalf.y,airportHalf.y))
                                   : Yard(Mathf.Clamp(position.x+64,-salvageHalf.x,salvageHalf.x),position.z+12);
            point.y=position.y;
            return point;
        }
    }
}
