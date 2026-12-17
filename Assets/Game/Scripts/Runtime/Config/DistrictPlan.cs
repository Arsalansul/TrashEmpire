using System;
using UnityEngine;

namespace TrashEmpire
{
    [CreateAssetMenu(menuName = "Trash Empire/District plan")]
    public sealed class DistrictPlan : ScriptableObject
    {
        public enum Goal { Sales, Purchase, Cleanup }

        [Serializable]
        public struct Quest
        {
            public string key;
            public Goal goal;
            public Upgrade upgrade;
            [Min(1)] public int target;
            [Min(0)] public int reward;

            public bool Met(ShiftModel model) => goal switch
            {
                Goal.Sales => model.Sold >= target,
                Goal.Cleanup => model.Cleaned == model.Total,
                _ => model.Has(upgrade)
            };
        }

        [Serializable]
        public struct Stage
        {
            [Range(0, 100)] public int percent;
            public GameObject prefab;
        }

        public Quest[] quests = Array.Empty<Quest>();
        public Stage[] stages = Array.Empty<Stage>();
        public GameObject conveyor;
        [Min(.01f)] public float deliveryInterval = .4f;
        [Min(.1f)] public float autosaveSeconds = 5;
        [Min(1)] public float targetSeconds = 300;
    }
}
