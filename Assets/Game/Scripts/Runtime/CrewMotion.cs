using UnityEngine;

namespace TrashEmpire
{
    // The character generator marks each rigid part in vertex alpha.
    [DisallowMultipleComponent]
    public sealed class CrewMotion : MonoBehaviour
    {
        internal Transform Hand => arms[1];
        internal Transform Chest => torso;
        internal bool CarryingSalvage { get; set; }
        public Transform Load { get; private set; }
        ShiftConfig.MotionSettings Settings;
        public float Burden { get; set; }
        float repairTime;
        GameObject hammer;

        internal void Repair(float seconds)
        {
            repairTime=seconds;
            if (seconds>0 && !hammer && Settings.repairHammer)
                hammer=Instantiate(Settings.repairHammer,Hand,false);
            if (hammer && hammer.activeSelf!=(seconds>0)) hammer.SetActive(seconds>0);
        }

        void HammerPose()
        {
            float cycle=Mathf.Repeat(repairTime*Settings.repairHitsPerSecond,1);
            // Long backswing, quick downstroke and a short rebound.
            float impact=cycle<.65f ? 1-Mathf.SmoothStep(0,1,cycle/.65f) :
                Mathf.SmoothStep(0,1,(cycle-.65f)/.26f);
            float lean=Mathf.Lerp(Settings.repairLean.x,Settings.repairLean.y,impact);
            torso.localPosition+=Vector3.down*(Settings.repairDip*impact);
            torso.localRotation=Quaternion.Euler(lean,12-24*impact,3-6*impact);
            head.localRotation=Quaternion.Euler(16-lean*.45f,7,0);
            Load.localRotation=Quaternion.Euler(-lean*.9f,0,0);
            arms[0].localRotation=Quaternion.Euler(-62+16*impact,0,-12);
            arms[1].localRotation=Quaternion.Euler(Mathf.Lerp(Settings.hammerAngles.x,Settings.hammerAngles.y,impact),0,7);
        }

        Transform torso, head;
        // Unity restores mutable fields during script reload, but skips readonly arrays.
        Transform[] legs = new Transform[2], arms = new Transform[2];
        Mesh skin;
        bool shared;
        internal float Protest, Strike;
        internal float Clock;
        internal bool Pedestrian, Seated, Applauding, Dancing;
        internal Mesh Rig => skin;
        Vector3 previous;
        float phase, gait, weight, reach, pickupTime;

        static Transform Joint(Transform parent, string label, Vector3 position)
        {
            var joint = new GameObject(label).transform;
            joint.SetParent(parent, false);
            joint.localPosition = position;
            return joint;
        }

        internal void Initialize(ShiftConfig.MotionSettings settings, Mesh reuse = null)
        {
            Settings = settings;
            ContactShadows.Person(transform);
            torso = Joint(transform, "Spine", new Vector3(0, .58f, 0));
            head = Joint(torso, "Head", new Vector3(0, .67f, 0));
            for (int i = 0; i < 2; i++)
            {
                int side = i * 2 - 1;
                legs[i] = Joint(transform, i == 0 ? "Left leg" : "Right leg", new Vector3(side * .165f, .57f, 0));
                arms[i] = Joint(torso, i == 0 ? "Left arm" : "Right arm", new Vector3(side * .35f, .48f, 0));
            }
            Load = Joint(torso, "Load", new Vector3(0, .66f, -.59f));
            var bones = new[] { torso, legs[0], legs[1], arms[0], arms[1], head };
            shared = reuse != null;
            if (shared) skin = reuse;
            else
            {
                var bind = new Matrix4x4[bones.Length];
                for (int i = 0; i < bind.Length; i++)
                    bind[i] = bones[i].worldToLocalMatrix * transform.localToWorldMatrix;

                skin = Instantiate(GetComponent<MeshFilter>().sharedMesh);
                var colors = skin.colors32;
                var weights = new BoneWeight[colors.Length];
                for (int i = 0; i < weights.Length; i++)
                {
                    int id = colors[i].a;
                    weights[i] = new BoneWeight { boneIndex0 = id < bones.Length ? id : 0, weight0 = 1 };
                }
                skin.bindposes = bind;
                skin.boneWeights = weights;
            }
            var source = GetComponent<MeshRenderer>();
            var target = Joint(transform, "Body", Vector3.zero).gameObject.AddComponent<SkinnedMeshRenderer>();
            target.sharedMaterial = source.sharedMaterial;
            target.bones = bones;
            target.rootBone = transform;
            target.sharedMesh = skin;
            target.localBounds = new Bounds(Vector3.up, new Vector3(2, 3, 2.6f));
            source.enabled = false;
        }

        void OnEnable()
        {
            previous = transform.position;
            if (!skin || (legs[0] && legs[1] && arms[0] && arms[1])) return;
            // Rebind live characters created before the reload without creating another skeleton.
            var body = transform.Find("Body");
            if (!body || !body.TryGetComponent<SkinnedMeshRenderer>(out var renderer)) return;
            var bones = renderer.bones;
            if (bones.Length != 6) return;
            legs[0] = bones[1];
            legs[1] = bones[2];
            arms[0] = bones[3];
            arms[1] = bones[4];
        }
        void OnDestroy() { if (skin && !shared) Destroy(skin); }
        public void Pickup() => pickupTime = Settings.pickupDuration;

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (!skin || dt <= 0 || !legs[0] || !legs[1] || !arms[0] || !arms[1]) return;
            Vector3 travel = transform.position - previous;
            previous = transform.position;
            travel.y = 0;
            float distance = Seated ? 0 : travel.magnitude;
            gait = Mathf.MoveTowards(gait, Mathf.Clamp01(distance / (dt * Settings.fullStrideSpeed)), dt * Settings.gaitResponse);
            weight = Mathf.MoveTowards(weight, Burden, dt * Settings.weightResponse);
            phase = (phase + distance * Settings.strideFrequency) % (Mathf.PI * 2);
            float swing = Mathf.Sin(phase) * gait;
            float bounce = Mathf.Cos(phase) * Mathf.Cos(phase) * gait;
            float breath = Mathf.Sin((Pedestrian ? Clock : Time.time) * Settings.breathFrequency) * (1 - gait);
            pickupTime = Mathf.Max(0, pickupTime - dt);
            reach = Mathf.Lerp(reach, Mathf.Sin(Mathf.PI * pickupTime / Settings.pickupDuration), 1 - Mathf.Exp(-Settings.reachResponse * dt));
            float pitch = Settings.pitch.x * gait + Settings.pitch.y * weight + Settings.pitch.z * reach;
            torso.localPosition = new Vector3(Settings.sway * swing, .58f + Settings.bounce * bounce + Settings.breathing * breath - Settings.bend * reach, 0);
            float shake = Mathf.Sin(Clock * 12) * Protest;
            torso.localRotation = Quaternion.Euler(pitch + 26 * Strike, 7 * swing + 19 * Strike, 3 * swing + 5 * shake);
            head.localRotation = Quaternion.Euler(-pitch * .62f + 2 * breath, -5 * swing + shake * 27, -2 * swing);
            Load.localRotation = Quaternion.Euler(-pitch * .8f + Settings.loadBounce * bounce, 0, -Settings.loadSway * swing);
            for (int i = 0; i < 2; i++)
            {
                float side = 2 * i - 1;
                if (Seated)
                {
                    legs[i].localRotation = Quaternion.Euler(-75+6*Mathf.Sin(Time.time*3+i),0,0);
                    arms[i].localRotation = Quaternion.Euler(-39+5*breath,0,side*8);
                    head.localRotation = Quaternion.Euler(3*breath,14*Mathf.Sin(Time.time+transform.position.x),0);
                    continue;
                }
                if (Applauding || Dancing)
                {
                    float beat = Mathf.Sin(Clock);
                    float hop = Mathf.Abs(beat);
                    torso.localPosition = new Vector3(.06f*beat,.58f+.09f*hop,0);
                    torso.localRotation = Quaternion.Euler(-6,10*beat,9*beat);
                    head.localRotation = Quaternion.Euler(-8+6*hop,0,-6*beat);
                    legs[i].localPosition = new Vector3(side*.165f,.57f+.05f*hop,0);
                    legs[i].localRotation = Quaternion.Euler(Dancing ? 24*beat*side : 0,0,side*5);
                    arms[i].localRotation = Applauding
                        ? Quaternion.AngleAxis(-side*(13+24*Mathf.Sin(Clock*2)),Vector3.up)*Quaternion.Euler(-102,0,0)
                        : Quaternion.Euler(-85+side*50*beat,0,side*(48+18*hop));
                    continue;
                }
                float stride = swing * side;
                float lift = Mathf.Max(0, side * Mathf.Cos(phase)) * gait;
                legs[i].localPosition = new Vector3(side * .165f, .57f + Settings.footLift * lift - .07f * stride * stride, 0);
                legs[i].localRotation = Quaternion.Euler(-Settings.legSwing * stride + 12 * lift, 0, 0);
                arms[i].localRotation = Quaternion.Euler(Settings.armSwing * stride - 34 * reach - 9 * weight - Protest * (55 + 18 * shake) - (i == 1 ? 123 : 52) * Strike, 0, side * (4 + 3 * breath + 41 * Protest));
            }
            if (repairTime>0) HammerPose();
            else if (CarryingSalvage)
            {
                arms[0].localRotation=Quaternion.Euler(-77,0,-10);
                arms[1].localRotation=Quaternion.Euler(-77,0,10);
            }
        }
    }
}
