using System;
using UnityEngine;

namespace TrashEmpire
{
    internal enum Investment { Crusher, Press, Sorter, Molder, Fountain, Garden, Lights, Collectors, Loaders, Freight }

    [Serializable]
    public sealed class DevelopmentPlan
    {
        [Min(1)] public int first=700, second=1800, third=3500;
        [Min(1)] public int productionPercent=15, crewPercent=10;
        [Min(1)] public int fountainPoints=5, gardenPoints=3, lightsPoints=5;
        public int Cost(int level)=>level==0?first:level==1?second:third;
        internal int Gain(Investment id)=>id switch {
            Investment.Fountain=>fountainPoints, Investment.Garden=>gardenPoints, Investment.Lights=>lightsPoints,
            Investment.Collectors or Investment.Loaders or Investment.Freight=>crewPercent,
            _=>productionPercent
        };
    }

    [Serializable]
    internal sealed class Development
    {
        public const int Count=10, Max=3;
        public int[] levels=new int[Count];
        public int Level(Investment id)=>levels[(int)id];

        public string Lock(Investment id,Workshop state,ShiftModel model)
        {
            var c=model.Config;
            var f=state.factory;
            int level=Level(id);
            if(level>=Max) return "dev.max";
            if(f.delivery.completed<1) return "dev.trip";
            if(level==1 && !state.salvageOpen) return "dev.yard";
            if(level==2 && !state.airportRestored) return "dev.air";
            bool open=id switch {
                Investment.Crusher=>model.Has(Upgrade.Crusher),
                Investment.Press=>state.paid>=c.playground.pressCost,
                Investment.Sorter=>f.sortingPaid>=c.factory.sortingCost,
                Investment.Molder=>f.moldPaid>=c.factory.moldCost,
                Investment.Collectors=>model.Has(Upgrade.Assistant) || f.workerPaid>=c.factory.workerCost,
                Investment.Loaders=>state.hired>=c.playground.loaderCost || f.porterHired,
                Investment.Freight=>state.haulerHired || state.airportOpen,
                _=>state.projects.Built(c.projects,(int)id-(int)Investment.Fountain)
            };
            return open ? null : id==Investment.Freight ? "dev.hire" : "dev.build";
        }

        public bool Buy(Investment id,Workshop state,ShiftModel model)
        {
            if(Lock(id,state,model)!=null) return false;
            int cost=model.Config.development.Cost(Level(id));
            if(model.Cash<cost) return false;
            model.Pay(cost,"dev_"+id);
            levels[(int)id]++;
            model.ParkChanged();
            return true;
        }
    }
}
