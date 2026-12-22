using UnityEngine;

namespace TrashEmpire
{
    [System.Serializable]
    public sealed class IndustryPlan
    {
        public float south = -21, entranceX = -31.35f, bridgeZ = -16.65f;
        [Min(.5f)] public float entranceRadius = 1.35f, bridgeRadius = .8f;
        public Vector2[] litter = {
            new(-44,-19),new(-42,-18),new(-40,-17.8f),new(-43,-20.4f),new(-38,-18.6f),
            new(-34,-19),new(-31,-19),new(-29,-20.3f),new(-26,-19),new(-25,-20.4f),
            new(-45,-12),new(-42,-12.2f),new(-39,-12.6f),new(-37,-13),new(-34,-12),
            new(-32,-13),new(-29,-12.5f),new(-25,-12)
        };

        public bool Inside(Vector3 at,PlaygroundPlan yard) =>
            at.x<=yard.origin.x+yard.halfSize.x && at.z<yard.origin.z-yard.halfSize.y;

        public Vector3 Guide(Vector3 at,Vector3 target,ShiftConfig c)
        {
            var yard = c.playground;
            bool from = Inside(at,yard), to = Inside(target,yard);
            if (from==to)
            {
                if (from && at.z>bridgeZ+1 && target.z<=bridgeZ && Mathf.Abs(at.x-entranceX)<entranceRadius)
                    return new Vector3(entranceX,0,bridgeZ);
                return target;
            }
            float east = yard.origin.x+yard.halfSize.x;
            float north = yard.origin.z-yard.halfSize.y;
            var other = from ? target : at;
            if (other.x<=east)
            {
                if (from && at.z<bridgeZ+1 && Mathf.Abs(at.x-entranceX)>entranceRadius)
                    return new Vector3(entranceX,0,bridgeZ);
                if (Mathf.Abs(at.x-entranceX)<entranceRadius && Mathf.Abs(at.z-north)<1.4f)
                    return new Vector3(entranceX,0,north+(from ? 2 : -2));
                return new Vector3(entranceX,0,north);
            }
            if (from && at.z>north-3 && at.x<entranceX-2)
                return new Vector3(entranceX,0,north-2);
            if (to && at.x> -c.halfWidth+.5f && Mathf.Abs(at.z-bridgeZ)>bridgeRadius)
                return new Vector3(-c.halfWidth+1,0,bridgeZ);
            return new Vector3(from ? -c.halfWidth+1 : east-1,0,bridgeZ);
        }
    }
}
