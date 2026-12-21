using UnityEngine;

namespace TrashEmpire
{
    internal sealed class ProjectView
    {
        readonly Playground yard;
        readonly ShiftModel model;
        readonly ProjectPlan plan;
        readonly Transform root;
        readonly Transform[] views = new Transform[3];
        readonly Transform[] banners = new Transform[3];
        public int Preview { get; private set; } = -1;

        [VContainer.Inject]
        public ProjectView(Playground yard, CityShift city, ShiftModel model)
        {
            this.yard = yard;
            this.model = model;
            plan = model.Config.projects;
            root = city.transform;
        }

        public Vector3 Location(int id) => id switch
        {
            0 => Vector3.zero, 1 => plan.gardenPosition, _ => yard.RideView.position
        };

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
                }
                if (views[id]) views[id].gameObject.SetActive(visible);
            }
            Place(0,plan.fountain,Preview==0 || progress.Built(plan,0) && !model.Residents.districts[1].broken);
            Place(1,plan.garden,Preview==1 || progress.Built(plan,1));
            Place(2,plan.lights,Preview==2 || progress.Built(plan,2));
            var style = progress.lagoon ? plan.lagoon : plan.sunset;
            bool festival = progress.Remaining(trips)>0;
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
                }
            }
        }
    }
}
