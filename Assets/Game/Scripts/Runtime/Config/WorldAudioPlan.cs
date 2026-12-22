using UnityEngine;

namespace TrashEmpire
{
    [System.Serializable]
    public sealed class WorldLoop
    {
        public AudioClip clip;
        [Range(0,1)] public float volume;
        [Min(0)] public float near, radius;

        public WorldLoop(float gain, float near, float radius)
        {
            volume = gain;
            this.near = near;
            this.radius = radius;
        }

        internal float Gain(float distance)
        {
            if (distance >= radius) return 0;
            if (distance <= near) return volume;
            return volume * Mathf.SmoothStep(1, 0, Mathf.InverseLerp(near,radius,distance));
        }
    }

    [System.Serializable]
    public sealed class WorldAudioPlan
    {
        [Range(0,1)] public float volume = .7f, stereoWidth = .85f;
        [Min(0)] public float fadeSeconds = .18f;
        [Range(0,1)] public float truckIdleVolume = .35f;
        [Range(.1f,2)] public float truckIdlePitch = .8f, truckFullPitch = 1.25f;
        public WorldLoop crusher = new(.44f,2,12), conveyor = new(.24f,2,9),
            press = new(.45f,2,12), sorter = new(.34f,2,10), molder = new(.42f,2,12),
            loader = new(.4f,2,11), truck = new(.38f,2,14), fountain = new(.48f,2,13);
    }
}
