using UnityEngine;

namespace TrashEmpire
{
    internal sealed class PedestrianSystem
    {
        sealed class Walker
        {
            public WalkingRoute path;
            public int district, next, variant;
            public Vector2 position;
            public float clock, speed;
            public CrewMotion body;
        }

        readonly Walker[] walkers;
        readonly Mesh[] rigs;
        readonly Transform root;
        readonly CityUpkeep upkeep;
        readonly ShiftConfig config;
        readonly Camera camera;
        readonly ParkSession park;
        readonly Playground yard;
        readonly MarketSession market;
        CrowdPlan Plan => config.crowd;
        Walker culprit;
        float attack;
        bool requested;
        public int Active { get; private set; }
        public int Visible { get; private set; }
        public int Attacking => culprit?.district ?? -1;

        [VContainer.Inject]
        public PedestrianSystem(CityShift city, Camera camera, CityUpkeep upkeep, ParkSession park,
            Playground yard, MarketSession market)
        {
            this.camera = camera;
            this.upkeep = upkeep;
            this.park = park;
            this.yard = yard;
            this.market = market;
            config = city.config;
            root = new GameObject("Pedestrians").transform;
            root.SetParent(city.transform, false);
            rigs = new Mesh[Plan.people.Length];
            int total = 0;
            for (int i = 0; i < ResidentState.Areas; i++) total += Plan.Route(i).count;
            walkers = new Walker[total];
            int k = 0;
            for (int i = 0; i < ResidentState.Areas; i++)
            {
                var path = Plan.Route(i);
                float length = 0;
                var points = path.points;
                for (int j = 0; j < points.Length; j++)
                    length += Vector2.Distance(points[j],points[(j+1)%points.Length]);
                for (int j = 0; j < path.count; j++)
                {
                    float along = length * j / path.count;
                    int segment = 0;
                    while (segment < points.Length-1)
                    {
                        float span = Vector2.Distance(points[segment],points[segment+1]);
                        if (along < span) break;
                        along -= span;
                        segment++;
                    }
                    int next = (segment+1)%points.Length;
                    walkers[k] = new Walker { district = i, path = path, variant = k % rigs.Length,
                        position = Vector2.MoveTowards(points[segment],points[next],along),
                        next = next, clock = j * Plan.gestureInterval/path.count, speed = Plan.speed };
                    k++;
                }
            }
        }

        // Only commit damage on the last blow. Cleaning in time stops the incident.
        public bool Ready(int area)
        {
            if (culprit == null)
            {
                float best = float.MaxValue;
                foreach (var w in walkers)
                {
                    if (w.district != area) continue;
                    float distance = (w.position-w.path.points[0]).sqrMagnitude;
                    if (distance >= best) continue;
                    best = distance;
                    culprit = w;
                }
                attack = 0;
            }
            if (culprit.district != area) return false;
            requested = true;
            return attack >= Plan.strikeSeconds;
        }

        public void Tick(float dt)
        {
            if (!requested || attack >= Plan.strikeSeconds)
            {
                if (culprit != null) culprit.next = 0;
                culprit = null;
            }
            requested = false;
            int open = market.Open ? 4 : yard.Active ? 3 : park.Open ? 2 : 1;
            Active = Visible = 0;
            foreach (var w in walkers)
            {
                if (w.district >= open) continue;
                Active++;
                w.clock += dt;
                float anger = upkeep.State.districts[w.district].anger;
                float period = w.clock % Plan.gestureInterval;
                float intensity = anger >= upkeep.Plan.warning ? 1 : anger >= upkeep.Plan.complaints ? .55f : 0;
                float protest = period < Plan.gestureSeconds ? intensity * Mathf.Sin(Mathf.PI*period/Plan.gestureSeconds) : 0;
                var goal = w.path.points[w.next];
                float strike = 0;
                if (culprit == w)
                {
                    goal = w.path.impact;
                    protest = 0;
                    w.position = Vector2.MoveTowards(w.position,goal,Plan.rushSpeed*dt);
                    if (w.position == goal)
                    {
                        attack += dt;
                        strike = Mathf.Abs(Mathf.Sin(Mathf.PI*Plan.strikes*Mathf.Clamp01(attack/Plan.strikeSeconds)));
                        goal += w.path.facing;
                    }
                }
                else
                {
                    w.position = Vector2.MoveTowards(w.position,goal,w.speed*dt*(1-protest));
                    if (w.position == goal) w.next = (w.next+1)%w.path.points.Length;
                }
                Draw(w, goal-w.position, dt, protest, strike);
            }
        }

        void Draw(Walker w, Vector2 direction, float dt, float protest, float strike)
        {
            Vector3 world = new(w.position.x,Plan.ground,w.position.y);
            var point = camera.WorldToViewportPoint(world);
            float margin = Plan.cameraMargin;
            if (point.z <= 0 || point.x < -margin || point.y < -margin || point.x > 1+margin || point.y > 1+margin)
            {
                if (w.body && w.body.gameObject.activeSelf) w.body.gameObject.SetActive(false);
                return;
            }
            Visible++;
            if (!w.body)
            {
                var person = w.body = Object.Instantiate(Plan.people[w.variant],root);
                person.transform.localScale = Vector3.one * Plan.height;
                person.Initialize(config.motion,rigs[w.variant]);
                rigs[w.variant] = person.Rig;
                person.Pedestrian = true;
                person.gameObject.SetActive(false);
            }
            var body = w.body;
            var t = body.transform;
            t.position = world;
            if (direction.sqrMagnitude > 0)
            {
                var rotation = Quaternion.LookRotation(new Vector3(direction.x,0,direction.y));
                t.rotation = body.gameObject.activeSelf ? Quaternion.RotateTowards(t.rotation,rotation,Plan.turnSpeed*dt) : rotation;
            }
            body.Clock = w.clock;
            body.Protest = protest;
            body.Strike = strike;
            if (!body.gameObject.activeSelf) body.gameObject.SetActive(true);
        }
    }
}
