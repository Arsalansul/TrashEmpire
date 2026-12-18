using UnityEngine;

namespace TrashEmpire
{
    [System.Serializable]
    public sealed class FinalePlan
    {
        [Min(.1f)] public float travelSeconds = 1.55f, holdSeconds = 1.2f;
        public Vector2 market = new(0,43), park = new(0,0);
        [Min(1)] public float marketSize = 14, parkSize = 8, playgroundSize = 10;
    }
}
