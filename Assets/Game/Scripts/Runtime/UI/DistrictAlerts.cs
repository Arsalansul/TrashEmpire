namespace TrashEmpire
{
    internal static class DistrictAlerts
    {
        internal enum Stage { Safe, Risk, Broken, Urgent, Ruins }
        internal static Stage StageOf(Neighborhood d,ResidentPlan p)
        {
            if(!d.broken) return d.anger>=p.warning && p.AngerRate(d.Count)>0 ? Stage.Risk : Stage.Safe;
            if(d.ruined) return Stage.Ruins;
            return d.brokenSeconds>=p.smokeSeconds ? Stage.Urgent : Stage.Broken;
        }

        internal static string Loss(GameText text,int target,ResidentPlan plan)
        {
            if(target is not (1 or 5 or 6)) return text["risk.loss"+target];
            string growth=plan.amenityReduction==50 ? text["risk.double"] :
                plan.amenityReduction>0 ? text.Format("risk.slow",plan.amenityReduction) : "";
            return text.Format("risk.loss"+target,growth).TrimEnd();
        }

        internal static void TeachRepair(CityUpkeep city,ShiftModel model,HudMenus menus)
        {
            if(menus.IsOpen || !model.Tutorial.Enabled || (model.Tutorial.Progress & Lessons.Vandalism)!=0) return;
            for(int i=0;i<city.Open;i++){
                var d=city.State.districts[i];
                if(!d.broken || d.ruined || (city.Target==i && city.Work>0)) continue;
                model.Tutorial.Complete(Lessons.Vandalism);
                menus.Repair(i,true);
                model.ParkChanged();
                return;
            }
        }
    }
}
