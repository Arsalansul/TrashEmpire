using UnityEngine;

namespace TrashEmpire
{
    internal sealed class DistrictView
    {
        readonly DistrictPlan plan;
        readonly GameObject[] stages;
        readonly GameObject conveyor;
        public Transform Conveyor => conveyor.transform;

        [VContainer.Inject]
        public DistrictView(CityShift city, DistrictPlan plan)
        {
            this.plan = plan;
            var root = new GameObject("District restoration").transform;
            root.SetParent(city.transform, false);
            stages = new GameObject[plan.stages.Length];
            for (int i = 0; i < stages.Length; i++)
                stages[i] = Object.Instantiate(plan.stages[i].prefab, root);
            conveyor = Object.Instantiate(plan.conveyor, root);
        }

        public void Refresh(ShiftModel model)
        {
            for (int i = 0; i < stages.Length; i++)
                stages[i].SetActive(model.Cleaned * 100 >= model.Total * plan.stages[i].percent);
            conveyor.SetActive(model.Has(Upgrade.Conveyor));
        }
    }
}
