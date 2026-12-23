using UnityEngine;

namespace TrashEmpire
{
    [System.Serializable]
    public sealed class AudioPlan
    {
        [Range(0,1)] public float musicVolume = .35f, effectsVolume = .75f, clickVolume = .6f;
        [Min(0)] public float repeatDelay = .08f;
        public WorldAudioPlan world = new();
        [Header("Music loops (city is the fallback)")]
        public AudioClip city, market, park, playground, carousel, industry;
        [Header("Interface and progress")]
        public AudioClip click, toggle, windowOpen, windowClose, sale, upgrade, restored, damage, repair, orderComplete;
        [Header("Collection")]
        public AudioClip bottle, glass, cardboard, product;
        [Header("Production")]
        public AudioClip[] crusherHits;
        public AudioClip pressFeed, pressReady, install;
    }
}
