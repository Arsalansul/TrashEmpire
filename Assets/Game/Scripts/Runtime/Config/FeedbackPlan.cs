using UnityEngine;

namespace TrashEmpire
{
    [System.Serializable]
    public sealed class FeedbackPlan
    {
        [Min(.1f)] public float stationRadius = 3.95f;
        [Min(.1f)] public float noticeSeconds = 2.1f, collectionSeconds = .45f,
            paymentSeconds = 1.15f, constructionSeconds = .58f;
        [Min(0)] public float purchaseHintSeconds = 3;
        [Range(0, .5f)] public float pulse = .16f;
        [Min(0)] public float coinSeconds = .52f, coinArc = 76;
        [Min(0)] public float arrowBounce = 7, arrowFrequency = 5;
        [Min(.01f)] public float helperSearchInterval = .25f, helperReach = .82f;
    }
}
