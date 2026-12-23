using UnityEngine;

namespace TrashEmpire
{
    // Animate a private copy. The source prefab stays unchanged across previews and saves.
    internal sealed class ProjectEffects
    {
        readonly int site;
        readonly Transform root;
        readonly Mesh mesh;
        readonly Vector3[] source, vertices;
        readonly Color[] original, colors;
        readonly float[] phase;
        readonly ProjectPlan plan;
        readonly Transform[] wings;
        readonly ParticleSystem spray;
        readonly Transform[] benches;
        bool finished;
        // The illuminated prefab has eight stepped jets around the bowl.
        const int Jets = 8;
        readonly float[] heights = new float[Jets];
        readonly Color[] tint = new Color[Jets];

        Color WaterColor(float time, float offset) =>
            Color.HSVToRGB(Mathf.Repeat(time * plan.hueSpeed + offset, 1), .86f, 1);

        void Choreograph(float time)
        {
            float beat = time * plan.jetSpeed;
            float cycle = Mathf.Repeat(time / plan.patternSeconds, 3);
            int pattern = (int)cycle;
            float blend = Mathf.SmoothStep(0,1,cycle-pattern);
            for (int i=0; i<Jets; i++)
            {
                float offset = (float)i / Jets;
                float chase = Mathf.Sin(beat - offset * Mathf.PI * 2);
                float pairs = (i%2==0 ? 1 : -1) * Mathf.Cos(beat);
                float pulse = Mathf.Sin(beat);
                float wave = pattern switch
                {
                    0 => Mathf.Lerp(chase,pairs,blend),
                    1 => Mathf.Lerp(pairs,pulse,blend),
                    _ => Mathf.Lerp(pulse,chase,blend)
                };
                heights[i] = .5f + .5f * wave;
                tint[i] = WaterColor(time,offset);
            }
        }

        public ProjectEffects(int site, Transform root, ProjectPlan plan)
        {
            this.site = site;
            this.root = root;
            this.plan = plan;
            var filter = root.GetComponent<MeshFilter>();
            mesh = Object.Instantiate(filter.sharedMesh);
            filter.sharedMesh = mesh;
            mesh.MarkDynamic();
            source = mesh.vertices;
            vertices = mesh.vertices;
            original = mesh.colors;
            colors = mesh.colors;
            phase = new float[source.Length];
            for (int i=0;i<source.Length;i++)
            {
                if (site==2)
                {
                    // Place the running lights just below the outer edge of the canopy.
                    source[i].x *= 1.39f;
                    source[i].z *= 1.39f;
                    source[i].y -= .98f;
                }
                phase[i] = Mathf.Atan2(source[i].z,source[i].x);
            }
            if (site==2) mesh.bounds = new Bounds(Vector3.up*1.5f,new Vector3(6.4f,3.5f,6.4f));
            if (site==0)
                spray = Particles(root,plan.sprayRate,true);
            if (site!=1) return;
            benches = new Transform[root.childCount];
            for (int i=0;i<benches.Length;i++) benches[i] = root.GetChild(i);
            wings = new Transform[plan.wing ? plan.butterflies*2 : 0];
            for (int i=0;i<wings.Length;i++)
                wings[i] = Object.Instantiate(plan.wing,root);
        }

        public void Dispose() { if (mesh) Object.Destroy(mesh); }

        static ParticleSystem.MinMaxGradient PaperColors()
        {
            var ramp = new Gradient { mode = GradientMode.Fixed };
            ramp.colorKeys = new[] {
                new GradientColorKey(Color.yellow,0), new GradientColorKey(Color.yellow,.2f),
                new GradientColorKey(new Color(1,.1f,.26f),.4f),new GradientColorKey(Color.cyan,.6f),
                new GradientColorKey(new Color(.35f,1,.2f),.8f),new GradientColorKey(new Color(.95f,.26f,1),1)
            };
            return new ParticleSystem.MinMaxGradient(ramp) { mode = ParticleSystemGradientMode.RandomColor };
        }

        public static ParticleSystem Particles(Transform parent,int rate,bool water)
        {
            var go = new GameObject(water ? "Spray" : "Confetti");
            go.transform.SetParent(parent,false);
            go.transform.localPosition = Vector3.up*(water ? 1.7f : 2.5f);
            go.transform.localRotation = Quaternion.Euler(-90,0,0);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = Mathf.Max(128,rate*3);
            main.startLifetime = water ? 1.05f : 2.6f;
            main.startSize = new ParticleSystem.MinMaxCurve(water ? .045f : .09f,water ? .11f : .18f);
            main.gravityModifier = water ? 1.25f : .59f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(water ? 2f : 3f,water ? 4f : 5f);
            main.startColor = water
                ? new ParticleSystem.MinMaxGradient(new Color(.18f,.78f,1),Color.white)
                : PaperColors();
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = water ? .22f : 1.7f;
            shape.angle = water ? 17 : 48;
            var spin = ps.rotationOverLifetime;
            spin.enabled = true;
            spin.z = 9;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = parent.GetComponent<MeshRenderer>().sharedMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (rate>0) ps.Play();
            return ps;
        }

        internal void SetSpray(bool active)
        {
            if (!spray || spray.isPlaying == active) return;
            if (active) spray.Play();
            else spray.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        // ParkBuilder.Jets combines two pools and seven streams into one mesh.
        // Move the tips only, keeping both water surfaces fixed to their bowls.
        internal void DrawParkJets(float time, bool emit)
        {
            SetSpray(emit);
            float clock = time * plan.jetSpeed;
            float rise = plan.centerRise * (.6f + .4f * Mathf.Sin(clock));
            var centerTint = WaterColor(time,0);
            for (int i = 0; i < source.Length; i++)
            {
                var v = source[i];
                if (v.y < 1.8f) continue;
                float radius = v.x*v.x + v.z*v.z;
                bool center = radius < .1f;
                if (center && v.y < 2f || !center && v.y > 1.82f) continue;
                float angle = center ? 0 : Mathf.Round(phase[i] * 3 / Mathf.PI) * Mathf.PI / 3;
                float wave = Mathf.Sin(clock + angle);
                v.y += (center ? .42f : .26f) * wave;
                if (!emit && center) v.y += rise;
                vertices[i] = v;
                colors[i] = Color.Lerp(emit ? original[i] : centerTint,Color.white,.3f * (1 + wave));
            }
            mesh.vertices = vertices;
            mesh.colors = colors;
        }

        public void Draw(float time,float build)
        {
            if (site==1)
            {
                for (int i=0;i<benches.Length;i++)
                    benches[i].localScale = Vector3.one*Mathf.SmoothStep(0,1,(build-.35f-.18f*i)*3);
                for (int i=0;i<wings.Length;i++)
                {
                    float t = time*(.86f+.06f*(i/2))+i/2*2.4f;
                    wings[i].localPosition = new Vector3(4*Mathf.Sin(t),1.55f+.4f*Mathf.Sin(3*t),.85f*Mathf.Cos(t*2));
                    wings[i].localRotation = Quaternion.Euler(0,90*Mathf.Cos(t)+(i%2)*180,36+46*Mathf.Sin(time*24+t));
                    wings[i].localScale = Vector3.one*Mathf.Clamp01((build-.8f)*5);
                }
                if (build>=1 && finished) return;
                finished = build>=1;
            }
            SetSpray(build>.55f);
            if (site==0)
            {
                Choreograph(time);
                spray.transform.localPosition = Vector3.up * (1.7f + plan.centerRise * (.6f + .4f*Mathf.Sin(time*plan.jetSpeed)));
            }
            for (int i=0;i<vertices.Length;i++)
            {
                var v = source[i];
                if (site==1)
                {
                    float delay = v.x < -2 ? 0 : v.x>2 ? .32f : .16f;
                    v.y *= Mathf.SmoothStep(0,1,(build-delay)*3);
                }
                else
                {
                    float a = phase[i];
                    float wave = .5f+.5f*Mathf.Cos(a*3-time*plan.lightSpeed);
                    if (site==0)
                    {
                        int jet = (Mathf.RoundToInt(a * Jets / (2*Mathf.PI)) + Jets) % Jets;
                        float lift = heights[jet];
                        if (v.y>.76f)
                            v.y += (v.y-.66f) / 1.565f * (plan.outerRise * lift - .35f);
                        colors[i] = Color.Lerp(tint[jet],Color.white,.08f + .32f*lift);
                    }
                    else colors[i] = Color.Lerp(original[i]*.48f,Color.white,wave*wave*wave);
                    v.y *= Mathf.SmoothStep(0,1,(build-(a+Mathf.PI)*.085f)*2.2f);
                }
                vertices[i]=v;
            }
            mesh.vertices=vertices;
            if (site!=1) mesh.colors=colors;
        }
    }
}
