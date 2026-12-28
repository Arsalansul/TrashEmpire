namespace TrashEmpire
{
    [System.Flags]
    internal enum Lessons { None = 0, Disabled = 1, Recycling = 2, Residents = 4, Freight = 8, Movement = 16, Press = 32, ReplayFreight = 64,
        Magnet = 128, Filter = 256, Vandalism = 512 }

    // Derive the step from live objectives. Only persist lessons that can't be inferred from inventory.
    internal sealed class ShiftTutorial
    {
        internal Lessons Progress { get; set; }
        internal bool Enabled => (Progress & Lessons.Disabled) == 0;
        float shownSeconds;

        internal void Toggle()
        {
            Progress = Enabled ? Progress | Lessons.Disabled : Lessons.ReplayFreight;
            shownSeconds = 0;
        }

        internal void AdvancePickup(string key, float dt, float duration)
        {
            if (!Enabled || key is not ("coach.magnet" or "coach.filter")) return;
            shownSeconds += dt;
            if (shownSeconds < duration) return;
            Complete(key == "coach.magnet" ? Lessons.Magnet : Lessons.Filter);
            shownSeconds = 0;
        }
        internal void Complete(Lessons lesson) => Progress |= lesson;

        internal string Hint(ShiftModel model, Destination goal, string route, DeliveryState trip, bool ready, int open)
        {
            if (!Enabled) return null;
            if (trip.completed > 0 && (Progress & Lessons.ReplayFreight) == 0) Complete(Lessons.Freight);
            if (trip.Driving)
            {
                if ((Progress & Lessons.Freight) != 0) return null;
                return trip.phase switch
                {
                    Trip.Outbound => "coach.drive",
                    Trip.Returning => "coach.return",
                    _ => null
                };
            }
            if (route != null)
            {
                if ((Progress & Lessons.Freight) == 0)
                {
                    if (route is "trip.accept" or "trade.accept") return "coach.accept";
                    if (route == "trip.load") return ready ? "coach.board" : "coach.load";
                    if (route == "trip.board") return "coach.board";
                }
                if ((Progress & Lessons.Press) == 0)
                {
                    if (route == "yard.feed") return "coach.press";
                    if (route is "yard.take" or "yard.takeBlock") return "coach.output";
                    if (route == "yard.fit") return "coach.fit";
                }
                if (route != "learn.bottles") return route is "yard.collect" or "trade.collect"
                    ? CityHint(model,trip,open) : null;
            }
            if (goal == Destination.Gather && !model.Ready && model.Sold > 0 && model.AutoPickup)
            {
                if ((Progress & Lessons.Magnet) == 0) return "coach.magnet";
                if ((Progress & Lessons.Filter) == 0) return "coach.filter";
            }
            if (model.Next == Upgrade.Backpack)
            {
                if (model.Ready) return "coach.pack";
                if (goal == Destination.Sell) return "coach.sell";
                if (!model.AllowsPickup(Cargo.Bottle)) return null;
                if (model.Sold == 0 && (Progress & Lessons.Movement) == 0) return "coach.move";
                if (model.Count > 0) return "coach.collect";
                return model.Sold == 0 ? "coach.move" : "coach.again";
            }
            if (model.Next == Upgrade.Crusher && model.Ready) return "coach.build";
            if (model.Has(Upgrade.Crusher) && !model.Has(Upgrade.Conveyor) && !model.Ready &&
                (Progress & Lessons.Recycling) == 0)
            {
                if (goal == Destination.Load) return "coach.crusher";
                if (goal == Destination.Wait) return "coach.wait";
                if (goal == Destination.Pickup) return "coach.take";
                if (goal == Destination.Sell && model.CarryingProduct) return "coach.flakes";
            }
            return CityHint(model,trip,open);
        }

        string CityHint(ShiftModel model, DeliveryState trip, int open)
        {
            if ((Progress & Lessons.Residents) == 0 && trip.phase == Trip.Available)
                for (int i=0; i<open; i++)
                    if (model.Residents.districts[i].anger >= model.Config.residents.complaints)
                        return "coach.city";
            return null;
        }
    }
}
