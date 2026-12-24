using UnityEngine;

namespace TrashEmpire
{
    [System.Serializable]
    public sealed class SalvagePlan
    {
        public Vector2 salvageCenter = new(-64,-12), airportCenter = new(-64,21);
        public Vector2 salvageHalf = new(15,12), airportHalf = new(17,17);
        public float gateX = -46, passage = 1.6f, margin=.6f, reach=2.4f;
        [Min(1)] public int trips=3, admission=5000, flightsCost=20000, requiredCars=3;
        [Min(1)] public int tireReward=200, metalReward=600, aircraftReward=15000;
        public float spacing=7;
        public Vector3 Yard(float x,float z) => new(salvageCenter.x+x,0,salvageCenter.y+z);
        public Vector3 Air(float x,float z) => new(airportCenter.x+x,0,airportCenter.y+z);

        public Vector3 Move(Vector3 p,Vector3 d,float bridge,bool airport)
        {
            float east=salvageCenter.x+salvageHalf.x;
            if (p.z<=salvageCenter.y+salvageHalf.y && (p.x>east || d.x>east))
            {
                if (Mathf.Abs(p.z-bridge)>passage) d.x=east;
                else
                {
                    d.z=Mathf.Clamp(d.z,bridge-passage,bridge+passage);
                    d.x=Mathf.Min(gateX+.1f,d.x);
                    return d;
                }
            }
            float north=salvageCenter.y+salvageHalf.y;
            float south=airportCenter.y-airportHalf.y;
            if (airport && (p.z>north && p.z<south || d.z>north && d.z<south) &&
                Mathf.Abs(p.x-salvageCenter.x)<=passage)
            {
                d.x=Mathf.Clamp(d.x,salvageCenter.x-passage,salvageCenter.x+passage);
                return d;
            }
            bool air=airport && p.z>=south;
            var center=air?airportCenter:salvageCenter;
            var extent=air?airportHalf:salvageHalf;
            d.x=Mathf.Clamp(d.x,center.x-extent.x+margin,center.x+extent.x);
            d.z=Mathf.Clamp(d.z,center.y-extent.y,center.y+extent.y);
            return d;
        }
    }
}
