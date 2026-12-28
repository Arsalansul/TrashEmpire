using UnityEngine;

namespace TrashEmpire
{
    internal enum Recipe { None, Plastic, Paper, Blocks, Glass, Crate }

    internal readonly struct StationStatus
    {
        public readonly Recipe Kind;
        public readonly int Input, Required, Output;
        public readonly float Seconds, Progress;
        public readonly bool Blocked;

        public StationStatus(Recipe kind, int input, int required, int output, float seconds,
            float progress, bool blocked = false)
        {
            Kind = kind;
            Input = input;
            Required = required;
            Output = output;
            Seconds = seconds;
            Progress = Mathf.Clamp01(progress);
            Blocked = blocked;
        }

        public (string title,string action) Warning(ShiftModel model)
        {
            (Cargo raw,Cargo product,Stop station,int limit,string take) info;
            switch (Kind)
            {
                case Recipe.Glass:
                    info=(Cargo.Glass,Cargo.SortedGlass,Stop.Sorter,model.Config.factory.capacity,"recipe.takeGlass");
                    break;
                case Recipe.Crate:
                    info=(Cargo.Block,Cargo.Crate,Stop.Molder,Mathf.Max(model.Config.factory.capacity,Required),"recipe.takeCrate");
                    break;
                case Recipe.Plastic:
                    info=(Cargo.Bottle,Cargo.Flakes,Stop.Crusher,model.Line.Recipe.inputCapacity,"recipe.takeFlakes");
                    break;
                default: return default;
            }
            if (!model.Operational(Kind==Recipe.Plastic ? 0 : 4)) return default;
            if (!Blocked)
                return Input>=info.limit && model.Carries(info.raw) ? ("recipe.queue","recipe.wait") : default;
            const string full="recipe.outputFull";
            if (Kind==Recipe.Plastic && model.Has(Upgrade.Conveyor)) return (full,"recipe.conveyor");
            if (!model.CanCarry(info.product)) return (full,"recipe.space");
            if (!model.AllowsPickup(info.product)) return (full,model.AutoPickup ? "recipe.filter" : "pickup.resume");
            if (model.ReservedOutput.HasValue && model.ReservedOutput!=info.station) return (full,"recipe.route");
            return (full,info.take);
        }

        public static StationStatus Press(Workshop state, PlaygroundPlan p, Cargo held,float speed=1)
        {
            bool block = state.job == Cargo.Block || state.remaining <= 0 &&
                (state.flakes >= p.inputPerUnit || held != Cargo.Cardboard && state.boxes == 0 &&
                 (state.flakes + state.shipment + state.blocks > 0));
            // The press removes the active batch from its input as soon as it starts.
            int active = state.remaining > 0 ? p.inputPerUnit : 0;
            return new StationStatus(block ? Recipe.Blocks : Recipe.Paper,
                active + (block ? state.flakes : state.boxes), p.inputPerUnit,
                block ? state.blocks : state.bales, p.pressSeconds/speed,
                active > 0 ? 1 - state.remaining / p.pressSeconds : 0);
        }

        public static StationStatus Nearby(CityShift city, ShiftModel model, Playground yard, FactorySession factory, ConveyorView conveyor)
        {
            var c = model.Config;
            var p = c.playground;
            var f = c.factory;
            Vector3 feet = city.worker.position;
            bool Near(Vector3 point) => (feet-point).sqrMagnitude <= c.feedback.stationRadius*c.feedback.stationRadius;
            if (yard.Inside && yard.Built && Near(p.origin+p.press))
                return Press(yard.State,p,model.Carries(Cargo.Cardboard) ? Cargo.Cardboard : model.Load,model.Rate(Investment.Press));
            if (factory.Open)
            {
                var s = factory.State;
                if (factory.Molding && Near(f.moldingPosition))
                    return new StationStatus(Recipe.Crate,s.blocks,f.blocksPerCrate,s.crates,
                        f.moldSeconds/model.Rate(Investment.Molder),s.moldElapsed/f.moldSeconds,s.crates>=f.capacity);
                if (factory.Sorting && Near(f.sortingPosition))
                    return new StationStatus(Recipe.Glass,s.glass,1,s.sorted,
                        f.sortSeconds/model.Rate(Investment.Sorter),s.sortElapsed/f.sortSeconds,s.sorted>=f.SortedCapacity);
            }
            if (model.Has(Upgrade.Crusher) && (Near(city.crusher) || Near(conveyor.transform.TransformPoint(conveyor.pickup))))
            {
                var line = model.Line;
                return new StationStatus(Recipe.Plastic,line.Input,1,line.Output,line.Recipe.secondsPerItem/model.Rate(Investment.Crusher),
                    line.Progress,line.Output>=line.Capacity);
            }
            return default;
        }
    }
}
