using UnityEngine;

namespace TrashEmpire
{
    internal sealed class ProjectView : System.IDisposable
    {
        readonly Playground yard;
        readonly Transform parkWater;
        ProjectEffects parkJets;
        readonly ShiftModel model;
        readonly ProjectPlan plan;
        readonly Transform root;
        readonly ShiftConfig config;
        readonly ProjectEffects[] effects = new ProjectEffects[3];
        readonly Transform[,] balloons = new Transform[3,2];
        readonly CrewMotion[] audience;
        readonly Mesh[] rigs;
        readonly Transform[] guests = new Transform[3];
        readonly Transform[] views = new Transform[3];
        readonly Transform[] banners = new Transform[3];
        public int Preview { get; private set; } = -1;

        [VContainer.Inject]
        public ProjectView(Playground yard, CityShift city, ShiftModel model, ParkSession park)
        {
            parkWater = park.FountainView;
            this.yard = yard;
            this.model = model;
            config = model.Config;
            plan = config.projects;
            audience = new CrewMotion[plan.spectators];
            rigs = new Mesh[config.crowd.people.Length];
            root = city.transform;
        }

        public Vector3 Location(int id) => id switch
        {
            0 => Vector3.zero, 1 => plan.gardenPosition, _ => yard.RideView.position
        };

        public void Dispose()
        {
            parkJets?.Dispose();
            foreach (var item in effects) item?.Dispose();
        }

        CrewMotion Person(Transform parent,int index)
        {
            int kind = index % rigs.Length;
            var person = Object.Instantiate(config.crowd.people[kind],parent);
            person.Initialize(config.motion,rigs[kind]);
            rigs[kind] = person.Rig;
            person.transform.localScale = Vector3.one*config.crowd.height;
            return person;
        }

        void SeatGuests(int id)
        {
            if (guests[id]) return;
            var group = guests[id] = new GameObject("Visitors").transform;
            group.SetParent(views[id],false);
            bool ride = id==2;
            int count = ride ? Mathf.Min(config.playground.seats,plan.riders) : 2;
            for (int i=0;i<count;i++)
            {
                var person = Person(group,i+id);
                person.Seated = true;
                var t = person.transform;
                if (ride)
                {
                    var seat = yard.Seat(i*config.playground.seats/count);
                    t.position = seat.position + Vector3.up*.55f + seat.forward*.21f;
                    t.rotation = seat.rotation;
                }
                else
                {
                    t.localPosition = new Vector3(i==0 ? -2.35f : 2.35f,.27f,-.12f);
                    t.localRotation = Quaternion.Euler(0,180,0);
                }
            }
        }

        public void Animate(Vector3 focus,float time,int opening,float build,bool cheering)
        {
            if (parkWater.gameObject.activeInHierarchy)
            {
                bool nearby = (focus-parkWater.position).sqrMagnitude < plan.effectRange*plan.effectRange;
                if (nearby)
                {
                    parkJets ??= new ProjectEffects(0,parkWater,plan);
                    parkJets.DrawParkJets(time,!views[0] || !views[0].gameObject.activeSelf);
                }
                else parkJets?.SetSpray(false);
            }
            if (yard.State.factory.delivery.completed==0) return;
            for (int i=0;i<views.Length;i++)
            {
                bool near = (focus-Location(i)).sqrMagnitude < plan.effectRange*plan.effectRange;
                if (banners[i])
                {
                    float size = opening==3 ? Mathf.SmoothStep(0,1,build) : 1;
                    banners[i].localScale = Vector3.one*size;
                    if (banners[i].gameObject.activeSelf != near)
                    {
                        banners[i].gameObject.SetActive(near);
                        if (near) banners[i].GetComponentInChildren<ParticleSystem>().Play();
                    }
                    for (int j=0;near && j<2;j++)
                        if (balloons[i,j]) balloons[i,j].localRotation = Quaternion.Euler(0,0,13*Mathf.Sin(time*2+i+j));
                }
                if (!views[i] || !views[i].gameObject.activeSelf) continue;
                float progress = opening==i ? build : 1;
                if (near) effects[i].Draw(time,progress);
                if (i==0) continue;
                bool show = near && progress>.87f && yard.State.projects.Built(plan,i);
                if (show) SeatGuests(i);
                if (guests[i] && guests[i].gameObject.activeSelf!=show) guests[i].gameObject.SetActive(show);
            }
            for (int i=0;i<audience.Length;i++)
            {
                if (cheering && !audience[i]) audience[i] = Person(root,i);
                var guest = audience[i];
                if (!guest) continue;
                if (guest.gameObject.activeSelf!=cheering) guest.gameObject.SetActive(cheering);
                if (!cheering) continue;
                float x = i-(audience.Length-1)*.5f;
                var t = guest.transform;
                t.position = focus+new Vector3(x*1.35f,config.crowd.ground,-3.35f+.18f*x*x);
                t.rotation = Quaternion.LookRotation(focus+Vector3.up*config.crowd.ground-t.position);
                guest.Applauding = true;
                guest.Clock = time*plan.danceSpeed+i;
            }
        }

        public void Burst(int id)
        {
            var target = id==3 ? banners[1] : views[id];
            if (!target || !target.gameObject.activeSelf) return;
            var burst = ProjectEffects.Particles(target,0,false);
            burst.Play();
            burst.Emit(plan.burstCount);
            Object.Destroy(burst.gameObject,3);
        }

        public void Show(int id)
        {
            Preview = id;
            Refresh();
        }

        public void Refresh()
        {
            var state = yard.State;
            int trips = state.factory.delivery.completed;
            if (trips < 1) return;
            var progress = state.projects;
            void Place(int id,Transform prefab,bool visible)
            {
                if (visible && !views[id] && prefab)
                {
                    views[id] = Object.Instantiate(prefab,id==2 ? yard.RideView : root);
                    views[id].position = Location(id);
                    effects[id] = new ProjectEffects(id,views[id],plan);
                }
                if (views[id]) views[id].gameObject.SetActive(visible);
            }
            Place(0,plan.fountain,Preview==0 || progress.Built(plan,0) && !model.Residents.districts[1].broken);
            Place(1,plan.garden,Preview==1 || progress.Built(plan,1));
            Place(2,plan.lights,(Preview==2 || progress.Built(plan,2)) && !model.Residents.districts[2].AmenityDown);
            var style = progress.lagoon ? plan.lagoon : plan.sunset;
            bool festival = progress.Remaining(trips)>0 && !model.Residents.districts[3].AmenityDown;
            for (int i=0;i<banners.Length;i++)
            {
                if (!festival)
                {
                    if (banners[i]) Object.Destroy(banners[i].gameObject);
                    banners[i] = null;
                }
                else if (!banners[i] && style)
                {
                    banners[i] = Object.Instantiate(style,root);
                    banners[i].position = Location(i)+plan.garlandOffset*(i==1 ? -1 : 1);
                    ProjectEffects.Particles(banners[i],plan.confettiRate,false);
                    for (int j=0;j<2 && plan.balloons;j++)
                    {
                        var cluster = balloons[i,j] = Object.Instantiate(plan.balloons,banners[i]);
                        cluster.localScale = Vector3.one*.72f;
                        cluster.localPosition = new Vector3(j==0 ? -3 : 3,3.55f,0);
                    }
                }
            }
        }
    }
}
