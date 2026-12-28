using UnityEngine;

namespace TrashEmpire
{
    // Stock is taken only on arrival. Until then the player can take it first.
    internal sealed class ProductionPorter
    {
        readonly Playground yard;
        readonly ShiftModel model;
        readonly Transform root;
        readonly ShiftConfig config;
        readonly FactoryPlan plan;
        readonly PlaygroundPlan site;
        FactoryState State => yard.State.factory;
        Transform actor, block, bale, crate;
        CrewMotion motion;
        Vector3 Press => site.origin+site.output;
        Vector3 Mold => plan.moldingPosition+plan.intake;
        Vector3 Output => plan.moldingPosition+plan.output;

        public ProductionPorter(Playground yard,ShiftModel model,Transform root)
        {
            this.yard=yard;
            this.model=model;
            this.root=root;
            config=model.Config;
            plan=config.factory;
            site=config.playground;
        }

        public bool Hire()
        {
            if(!yard.Active || !yard.Built || State.porterHired || model.Cash<plan.porterCost) return false;
            model.Pay(plan.porterCost,"porter");
            State.porterHired=true;
            model.ParkChanged();
            return true;
        }

        Transform CargoView(Transform prefab)
        {
            var item=Object.Instantiate(prefab,motion.Load);
            item.localPosition=Vector3.zero;
            return item;
        }

        public void Refresh()
        {
            bool show=yard.Active && State.porterHired;
            if(!show){ if(actor) actor.gameObject.SetActive(false); return; }
            if(!actor){
                actor=Object.Instantiate(plan.worker,root);
                motion=actor.GetComponent<CrewMotion>();
                motion.Initialize(config.motion);
                block=CargoView(site.block);
                bale=CargoView(site.bale);
                crate=CargoView(plan.crate);
            }
            actor.gameObject.SetActive(true);
            actor.position=State.porterPosition==Vector3.zero ? Press : State.porterPosition;
            motion.Burden=State.porterCount>0 ? 1 : 0;
            block.gameObject.SetActive(State.Carried(Cargo.Block)>0);
            bale.gameObject.SetActive(State.Carried(Cargo.Bale)>0);
            crate.gameObject.SetActive(State.Carried(Cargo.Crate)>0);
        }

        int NeededCrates => State.delivery.phase==Trip.Loading ?
            Mathf.Max(0,config.delivery.crates-State.delivery.loaded-model.Amount(Cargo.Crate)) : 0;

        int Available(Cargo kind)
        {
            var s=State;
            if(kind==Cargo.Bale) return model.Operational(2) ? yard.State.bales : 0;
            if(!yard.Finished || !model.MarketOpen || s.moldPaid<plan.moldCost || !model.Operational(4)) return 0;
            if(kind==Cargo.Crate) return Mathf.Min(NeededCrates,s.crates);
            if(!model.Operational(2) || yard.State.mode==PlasticMode.Sell) return 0;
            int required=yard.State.mode==PlasticMode.Produce ? plan.capacity :
                (NeededCrates-s.crates)*plan.blocksPerCrate-model.Amount(Cargo.Block);
            return Mathf.Min(yard.State.blocks,Mathf.Min(required,Mathf.Max(plan.capacity,plan.blocksPerCrate))-s.blocks);
        }

        Vector3 Destination(Cargo kind) => kind switch {
            Cargo.Crate=>config.delivery.boarding,
            Cargo.Block=>Mold,
            _=>site.origin+site.sale
        };

        bool Walk(Vector3 target,float dt)
        {
            var goal=config.industry.Guide(actor.position,target,config);
            goal.y=target.y=config.groundHeight;
            var dir=goal-actor.position;
            dir.y=0;
            if(dir.sqrMagnitude>.00001f) actor.forward=dir;
            State.porterPosition=actor.position=Vector3.MoveTowards(actor.position,goal,plan.porterSpeed*model.Rate(Investment.Loaders)*dt);
            return actor.position==target;
        }

        public void Tick(float dt)
        {
            var s=State;
            if(!s.porterHired || !yard.Active) return;
            if(!actor) Refresh();
            if(s.porterDelay>0){ s.porterDelay-=dt; return; }
            if(s.porterCount==0){
                var kind=Available(Cargo.Crate)>0 ? Cargo.Crate :
                    Available(Cargo.Block)>0 ? Cargo.Block : Cargo.Bale;
                int count=Mathf.Min(plan.porterBatch,Available(kind));
                if(count<=0 || !Walk(kind==Cargo.Crate?Output:Press,dt)) return;
                if(kind==Cargo.Crate) s.crates-=count;
                else if(kind==Cargo.Block) yard.State.blocks-=count;
                else yard.State.bales-=count;
                s.porterCargo=kind;
                s.porterCount=count;
            } else {
                var kind=s.porterCargo;
                if(!Walk(Destination(kind),dt)) return;
                if(kind==Cargo.Block && !model.Operational(4)) return;
                int count=s.porterCount;
                if(kind==Cargo.Block) s.blocks+=count;
                if(kind==Cargo.Crate){
                    // Manual loading can finish the order while the porter is walking.
                    int accepted=Mathf.Min(count,NeededCrates);
                    s.delivery.loaded+=accepted;
                    s.crates+=count-accepted;
                }
                s.porterCount=0;
                if(kind==Cargo.Bale) model.SellAssistantBatch(count,count*model.Price(kind,Kiosk.Playground));
            }
            s.porterDelay=plan.porterHandling;
            motion.Pickup();
            Refresh();
            model.ParkChanged();
        }
    }
}
