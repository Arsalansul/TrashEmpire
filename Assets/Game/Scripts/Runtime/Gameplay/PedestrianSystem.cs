using UnityEngine;

namespace TrashEmpire
{
    internal sealed class PedestrianSystem
    {
        sealed class Walker
        {
            public WalkingRoute path;
            public Vector2[] points;
            public float cooldown, shopping, carry, attack;
            public Vector2 shelf;
            public Transform drink;
            public int district, next, variant;
            public Vector2 position;
            public float clock, speed;
            public CrewMotion body;
            public bool dancing;
        }

        readonly Walker[] walkers;
        readonly Mesh[] rigs;
        readonly Transform root;
        readonly CityUpkeep upkeep;
        readonly ShiftConfig config;
        readonly Camera camera;
        readonly BottleField field;
        readonly Transform bottle;
        readonly ParkSession park;
        readonly Playground yard;
        readonly MarketSession market;
        CrowdPlan Plan => config.crowd;
        readonly Walker[] attackers=new Walker[ResidentState.Areas];
        public int Active { get; private set; }
        public int Visible { get; private set; }

        [VContainer.Inject]
        public PedestrianSystem(BottleField field, CityShift city, Camera camera, CityUpkeep upkeep, ParkSession park,
            Playground yard, MarketSession market)
        {
            this.camera = camera;
            this.field = field;
            bottle = city.bottlePrefab;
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
                int north = i == 0 ? Mathf.Min(path.count-1,Mathf.RoundToInt(path.count*Plan.northShare)) : 0;
                CreateGroup(i,path,path.points,path.count-north,ref k);
                if (north > 0) CreateGroup(i,path,Plan.northWalk,north,ref k);
            }
        }

        void CreateGroup(int i, WalkingRoute path, Vector2[] points, int count, ref int k)
        {
            float length = 0;
            for (int j = 0; j < points.Length; j++)
                length += Vector2.Distance(points[j],points[(j+1)%points.Length]);
            for (int j = 0; j < count; j++)
            {
                float along = length * j / count;
                int segment = 0;
                while (segment < points.Length-1)
                {
                    float span = Vector2.Distance(points[segment],points[segment+1]);
                    if (along < span) break;
                    along -= span;
                    segment++;
                }
                int next = (segment+1)%points.Length;
                walkers[k] = new Walker { district = i, path = path, points = points, variant = k % rigs.Length,
                    position = Vector2.MoveTowards(points[segment],points[next],along),
                    next = next, clock = j * Plan.gestureInterval/count, speed = Plan.speed };
                k++;
            }
        }

        // Damage is immediate. Each district animates independently.
        public bool BeginVandalism(int area)
        {
            Walker culprit=null;
            if (attackers[area] == null)
            {
                float best = float.MaxValue;
                foreach (var w in walkers)
                {
                    if (w.district != area || w.points != w.path.points) continue;
                    float distance = (w.position-w.path.points[0]).sqrMagnitude;
                    if (distance >= best) continue;
                    best = distance;
                    culprit = w;
                }
                attackers[area]=culprit;
                if (culprit!=null) culprit.attack=0;
            }
            return true;
        }

        public void Tick(float dt)
        {

            int open = market.Open ? 5 : yard.Active ? 3 : park.Open ? 2 : 1;
            bool celebrating=upkeep.Bonus(3);
            Active = Visible = 0;
            foreach (var w in walkers)
            {
                if (w.district >= open) continue;
                var culprit=attackers[w.district];
                if (culprit==w && (w.attack>=Plan.strikeSeconds || !upkeep.State.districts[w.district].broken)){
                    w.next=0;
                    attackers[w.district]=culprit=null;
                }
                Active++;
                w.clock += dt;
                float anger = upkeep.State.districts[w.district].anger;
                float period = w.clock % Plan.gestureInterval;
                float intensity = anger >= upkeep.Plan.warning ? 1 : anger >= upkeep.Plan.complaints ? .55f : 0;
                float protest = period < Plan.gestureSeconds ? intensity * Mathf.Sin(Mathf.PI*period/Plan.gestureSeconds) : 0;
                var goal = w.points[w.next];
                w.cooldown = Mathf.Max(0,w.cooldown-dt);
                w.carry = Mathf.Max(0,w.carry-dt);
                if (w.district == 0 && culprit != w && w.cooldown == 0 &&
                    field.Shop(new Vector3(w.position.x,0,w.position.y),Plan.shoppingRadius,out var shelf))
                {
                    w.shelf = new Vector2(shelf.x,shelf.z);
                    w.shopping = Plan.shoppingPause;
                    w.cooldown = Mathf.Max(Plan.shoppingCooldown,Plan.shoppingPause);
                    w.carry = Plan.drinkSeconds;
                    if (w.body) w.body.Pickup();
                }
                float strike = 0;
                w.dancing = culprit != w && w.shopping <= 0 && w.carry<=0 && protest==0 &&
                    celebrating &&
                    period < Plan.gestureInterval*.42f;
                if (culprit == w)
                {
                    bool amenity = upkeep.State.districts[w.district].AmenityDown;
                    var site = amenity ? upkeep.AmenitySite(w.district) : Vector3.zero;
                    goal = amenity ? new Vector2(site.x,site.z) : w.path.impact;
                    protest = 0;
                    w.position = Vector2.MoveTowards(w.position,goal,Plan.rushSpeed*dt);
                    if (w.position == goal)
                    {
                        w.attack += dt;
                        strike = Mathf.Abs(Mathf.Sin(Mathf.PI*Plan.strikes*Mathf.Clamp01(w.attack/Plan.strikeSeconds)));
                        if (amenity && w.district==2)
                        {
                            var toward = yard.RideView.position-site;
                            goal += new Vector2(toward.x,toward.z);
                        }
                        else goal += amenity ? Vector2.up : w.path.facing;
                    }
                }
                else if (w.dancing) goal = w.position + Vector2.down;
                else if (w.shopping > 0)
                {
                    w.shopping -= dt;
                    goal = w.shelf;
                    protest = 0;
                }
                else
                {
                    w.position = Vector2.MoveTowards(w.position,goal,w.speed*dt*(1-protest));
                    if (w.position == goal) w.next = (w.next+1)%w.points.Length;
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
                if (w.district == 0)
                {
                    w.drink = Object.Instantiate(bottle,person.Hand);
                    w.drink.localPosition = new Vector3(.1f,-.34f,.22f);
                }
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
            if (w.drink && w.drink.gameObject.activeSelf != (w.carry > 0)) w.drink.gameObject.SetActive(w.carry > 0);
            body.Dancing = w.dancing;
            body.Clock = w.dancing ? w.clock*config.projects.danceSpeed : w.clock;
            body.Protest = protest;
            body.Strike = strike;
            if (!body.gameObject.activeSelf) body.gameObject.SetActive(true);
        }
    }
}
