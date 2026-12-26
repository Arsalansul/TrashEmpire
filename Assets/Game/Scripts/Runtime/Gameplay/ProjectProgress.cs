using System;

namespace TrashEmpire
{
    [Serializable]
    internal sealed class ProjectProgress
    {
        public int fountain, garden, lights, festivalEnd;
        public bool lagoon;

        public int Paid(int id) => id switch
        {
            0 => fountain, 1 => garden, 2 => lights,
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };

        public bool Built(ProjectPlan p,int id) => Paid(id) >= p.Cost(id);
        public const int Total = 3;
        public int Completed(ProjectPlan p)
        {
            int count=0;
            for (int i=0;i<Total;i++) if (Built(p,i)) count++;
            return count;
        }
        public bool Complete(ProjectPlan p) => Completed(p)==Total;
        public int Remaining(int trips) => Math.Max(0,festivalEnd-trips);

        public bool Fund(ShiftModel model,int trips,int id,bool full)
        {
            var p = model.Config.projects;
            if (trips < 1 || Built(p,id) || model.Cash <= 0) return false;
            int due = p.Cost(id)-Paid(id);
            int amount = model.Pay(full ? due : Math.Min(due,p.installment));
            switch (id)
            {
                case 0: fountain += amount; break;
                case 1: garden += amount; break;
                case 2: lights += amount; break;
            }
            model.ParkChanged();
            return true;
        }

        public bool Celebrate(ShiftModel model,int trips,bool blue)
        {
            var p = model.Config.projects;
            if (trips < 1 || !Complete(p) || Remaining(trips)>0 || model.Cash<p.festivalCost) return false;
            model.Pay(p.festivalCost);
            festivalEnd = trips+p.festivalTrips;
            lagoon = blue;
            model.ParkChanged();
            return true;
        }
    }
}
