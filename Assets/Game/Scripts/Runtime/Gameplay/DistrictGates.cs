using UnityEngine;

namespace TrashEmpire
{
    internal sealed class DistrictGates
    {
        readonly PlaygroundPlan plan;
        readonly Transform[] arms;
        readonly Vector3[] points;
        float yardLift, industryLift;

        public Transform Arm(int index) => arms[index];
        public Vector3 Entrance => points[0];

        public DistrictGates(Transform parent, ShiftConfig config)
        {
            plan = config.playground;
            var industry = config.industry;
            float west = -config.halfWidth - plan.barrierInset;
            points = new[]
            {
                new Vector3(west,0,plan.origin.z),
                new Vector3(west,0,industry.bridgeZ),
                new Vector3(industry.entranceX,0,plan.origin.z-plan.halfSize.y-plan.barrierInset),
                new Vector3(0,0,config.passageStart+plan.barrierInset)
            };
            arms = new Transform[points.Length];
            Transform Place(string name, Vector3 at, float yaw, float width)
            {
                var gate = Object.Instantiate(plan.entrance,at,Quaternion.Euler(0,yaw,0),parent);
                gate.name = name;
                // Scale across the path, keeping the raised arm's height unchanged.
                gate.localScale = new Vector3(1,1,width / plan.barrierWidth);
                return gate.Find("Arm");
            }
            arms[0] = Place("Playground entrance",points[0],180,plan.barrierWidth);
            arms[1] = Place("Industrial footbridge",points[1],180,plan.bridgeWidth);
            arms[2] = Place("Industrial crossing",points[2],90,plan.barrierWidth);
            arms[3] = Place("Market entrance",points[3],90,config.passageHalfWidth*2);
            // The freight bypass has no pedestrian connection.
            Place("Freight road",new Vector3(config.halfWidth+plan.barrierInset,0,plan.freightZ),180,plan.freightWidth);
        }

        public string Hint(Vector3 player, bool active, bool finished, out Vector3 location)
        {
            for (int i=active ? 1 : 0; i<points.Length && !finished; i++)
            {
                if (i==2 && !active) continue;
                location = points[i];
                if ((player-location).sqrMagnitude < plan.signRange*plan.signRange)
                    return i==0 ? "yard.unlock" : "yard.finish";
            }
            location = default;
            return null;
        }

        public void Restore(bool active, bool finished)
        {
            yardLift = active ? 1 : 0;
            industryLift = finished ? 1 : 0;
            Apply();
        }

        public void Tick(float dt, bool finished)
        {
            if (yardLift >= 1 && (!finished || industryLift >= 1)) return;
            float step = dt / plan.liftSeconds;
            yardLift = Mathf.Clamp01(yardLift+step);
            if (finished) industryLift = Mathf.Clamp01(industryLift+step);
            Apply();
        }

        void Apply()
        {
            for (int i=0;i<arms.Length;i++)
                arms[i].localRotation = Quaternion.Euler(-90*Mathf.SmoothStep(0,1,i==0 ? yardLift : industryLift),0,0);
        }
    }
}
