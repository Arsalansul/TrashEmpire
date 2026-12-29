using UnityEngine;

namespace TrashEmpire
{
    internal sealed class DeliverySession
    {
        readonly CityShift city;
        readonly Camera camera;
        readonly ShiftModel model;
        readonly FactorySession factory;
        readonly Playground yard;
        readonly IShiftInput input;
        readonly IGameAudio audio;
        readonly DeliveryPlan p;
        readonly Transform truck;
        readonly Transform[] freight;
        readonly Transform cardboard, glass;
        readonly Vector3 parkedScale;
        readonly Quaternion parkedRotation;
        float speed;
        public Vector2 Stick { get; private set; }
        public DeliveryState State => factory.State.delivery;
        public bool Available => factory.Open && factory.Molding;
        public bool Driving => State.Driving;
        public float SpeedRatio => Mathf.Clamp01(speed/p.speed);
        public bool CanOrder => Available && State.phase == Trip.Available && State.unclaimedBackhaul==0;
        public bool CanBoard => Available && Loading && Ready && AtDock;
        public bool AtDock => Vector3.Distance(city.worker.position,p.boarding) < p.dockRadius;
        public bool Ready => State.loaded == p.crates;
        public bool Loading => State.phase == Trip.Loading;
        public int Required => p.crates;
        public int Value => p.crates * model.DeliveryPrice;
        public int Bonus => State.Bonus(p);
        public Vector3 Position => truck.position;
        public float Progress => State.phase switch
        {
            Trip.Outbound => (float)(State.waypoint-1)/(p.route.Length-1),
            Trip.Returning => (float)(p.route.Length-2-State.waypoint)/(p.route.Length-1),
            Trip.Unloading => 1f-(float)State.loaded/p.crates,
            _ => (float)State.loaded/p.crates
        };
        public string Hint => State.phase switch
        {
            Trip.Outbound => "trip.drive",
            Trip.Unloading => model.Operational(3) ? "trip.unload" : "civic.fix3",
            Trip.Returning => State.backhaul ? "trip.back" : "trip.home",
            _ => "trip.load"
        };

        [VContainer.Inject]
        public DeliverySession(CityShift city, Camera camera, ShiftModel model, FactorySession factory,
            Playground yard, IShiftInput input, IGameAudio audio, DeliveryPlan plan)
        {
            this.city = city;
            this.camera = camera;
            this.model = model;
            this.factory = factory;
            this.yard = yard;
            this.input = input;
            this.audio = audio;
            p = plan;
            truck = city.deliveryVan;
            parkedScale = truck.localScale;
            parkedRotation = truck.rotation;
            freight = new Transform[p.crates];
            for (int i=0;i<freight.Length;i++)
            {
                freight[i] = Object.Instantiate(model.Config.factory.crate,truck);
                int slot = i % p.deckSlots;
                float row = slot - (p.deckSlots-1)*.5f;
                freight[i].localPosition = p.displayOffset + Vector3.forward * (row*p.deckSpacing)
                    + Vector3.up * ((i/p.deckSlots)*model.Config.factory.stackStep/p.scale);
                freight[i].localScale = Vector3.one/p.scale;
            }
            cardboard = Object.Instantiate(model.Config.playground.cardboard,truck);
            glass = Object.Instantiate(model.Config.park.glass,truck);
            cardboard.localPosition = p.displayOffset + Vector3.left;
            glass.localPosition = p.displayOffset + Vector3.right;
            cardboard.localScale = glass.localScale = Vector3.one/p.scale;
        }

        public void Refresh()
        {
            bool parked = !Available;
            if (!parked && State.phase == Trip.Available)
            {
                State.position = p.Point(0);
                State.yaw = Quaternion.LookRotation(p.Point(1)-p.Point(0)).eulerAngles.y;
            }
            truck.localScale = parked ? parkedScale : Vector3.one * p.scale;
            truck.SetPositionAndRotation(parked ? p.Point(p.route.Length-1) : State.position,
                parked ? parkedRotation : Quaternion.Euler(0,State.yaw,0));
            city.worker.gameObject.SetActive(!Driving);
            for (int i=0;i<freight.Length;i++) freight[i].gameObject.SetActive(i<State.loaded);
            cardboard.gameObject.SetActive(State.phase == Trip.Returning && State.backhaul);
            glass.gameObject.SetActive(cardboard.gameObject.activeSelf);
        }

        public void Accept(bool collect)
        {
            if (!CanOrder) return;
            State.Accept(p,collect);
            if (yard.State.mode == PlasticMode.Sell) yard.State.mode = PlasticMode.Auto;
            model.ParkChanged();
        }

        public void Board()
        {
            if (!CanBoard || !State.Depart(p)) return;
            speed = 0;
            input.CancelDrag();
            model.ParkChanged();
        }

        public void Load(float dt)
        {
            if (!Loading || Ready || !AtDock) return;
            State.timer -= dt;
            if (State.timer > 0) return;
            if (State.Load(p,factory.State,model))
            {
                State.timer = p.loadingSeconds;
                audio.Play(Sound.PressFeed);
            }
        }

        public void Guide(ref Vector3 target, ref string hint)
        {
            if (!Loading || !Ready && factory.State.crates == 0 && !model.Carries(Cargo.Crate)) return;
            target = p.boarding;
            hint = Ready ? "trip.board" : "trip.load";
        }

        public Vector3 Drive(float dt, Vector2 center, float radius)
        {
            return Advance(dt,input.InputDirection(center,radius));
        }

        internal Vector3 Advance(float dt, Vector2 stick)
        {
            var s = State;
            Stick = Vector2.ClampMagnitude(stick,1);
            if (s.phase == Trip.Unloading)
            {
                speed = 0;
                int before = s.loaded;
                s.Unload(p,model,dt);
                if (before != s.loaded) audio.Play(Sound.Sale);
            }
            else
            {
                var goal = p.Point(s.waypoint);
                Vector3 direction = (goal - s.position).normalized;
                float throttle = Mathf.Max(0,Vector3.Dot(direction,new Vector3(Stick.x,0,Stick.y)));
                speed = Mathf.MoveTowards(speed,throttle*p.speed,p.acceleration*dt);
                s.yaw = Mathf.MoveTowardsAngle(s.yaw,Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg,p.steering*dt);
                s.position = Vector3.MoveTowards(s.position,goal,speed*dt);
                truck.SetPositionAndRotation(s.position,Quaternion.Euler(0,s.yaw,0));
                if (s.position == goal)
                {
                    s.Arrive(p,yard.State,model);
                    if (Driving && s.phase != Trip.Unloading) model.ParkChanged();
                    if (!Driving)
                    {
                        audio.Play(Sound.OrderComplete);
                        input.CancelDrag();
                        Stick = default;
                    }
                }
            }
            camera.orthographicSize = p.cameraSize;
            camera.transform.position = s.position - camera.transform.forward * model.Config.cameraDistance;
            return s.position + (p.Point(s.waypoint)-s.position).normalized * p.lookAhead;
        }
    }
}
