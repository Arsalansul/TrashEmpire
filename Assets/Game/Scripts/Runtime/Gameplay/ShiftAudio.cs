namespace TrashEmpire
{
    // Compare consecutive notifications so restoring a save never plays rewards.
    internal sealed class ShiftAudio
    {
        readonly WorldAudio world;
        readonly DeliverySession delivery;
        readonly IGameAudio audio;
        readonly ShiftModel model;
        readonly Playground yard;
        readonly ParkSession park;
        readonly CityShift scene;

        (int count, int sold, int input, int ready, int installed, int cardboard,
            Upgrade upgrade, bool press, bool loader, bool fountain, bool carousel) last;

        [VContainer.Inject]
        public ShiftAudio(WorldAudio world, DeliverySession delivery, IGameAudio audio, ShiftModel model, Playground yard, ParkSession park, CityShift scene)
        {
            this.world = world;
            this.delivery = delivery;
            this.audio = audio;
            this.model = model;
            this.yard = yard;
            this.park = park;
            this.scene = scene;
        }

        bool menuVisible;

        // Observe the final state once per frame. Rebuilding an open menu is silent.
        public void UpdateMenu(bool visible)
        {
            if (visible == menuVisible) return;
            menuVisible = visible;
            audio.Play(visible ? Sound.WindowOpen : Sound.WindowClose);
        }

        public void UpdateMusic()
        {
            if (delivery.Driving)
            {
                audio.SetMusic(delivery.Position.z >= model.Config.passageEnd ? MusicZone.Market : MusicZone.City);
                return;
            }
            var projects = model.Config.projects;
            bool nearRide = yard.Inside && !model.Residents.districts[2].AmenityDown && yard.State.projects.Built(projects,2) &&
                UnityEngine.Vector3.Distance(scene.worker.position,yard.RideView.position)<projects.musicRadius;
            audio.SetMusic(yard.InIndustry || scene.worker.position.x < model.Config.salvage.gateX ? MusicZone.Industry : nearRide ? MusicZone.Carousel : yard.Inside ? MusicZone.Playground :
                scene.worker.position.z >= model.Config.passageEnd ? MusicZone.Market :
                park.Open && park.Inside ? MusicZone.Park : MusicZone.City);
        }

        public void Remember()
        {
            var state = yard.State;
            last = (model.Count, model.Sold, model.Line.Input, state.blocks + state.bales, state.installed,
                model.Amount(Cargo.Cardboard), model.Next, yard.Built, yard.Hired, park.Running, yard.Finished);
        }

        public void OnChanged()
        {
            var before = last;
            Remember();
            if (last.count > before.count)
                audio.Play(model.LastAdded switch
                {
                    Cargo.Bottle => Sound.Bottle,
                    Cargo.Glass => Sound.Glass,
                    Cargo.Cardboard => Sound.Cardboard,
                    _ => Sound.Product
                });
            if (last.sold > before.sold) audio.Play(Sound.Sale);
            if (last.input > before.input) audio.Play(Sound.Crusher);
            if (last.ready > before.ready && world.CanHearPress()) audio.Play(Sound.PressReady);
            if (last.cardboard < before.cardboard && last.sold == before.sold)
                audio.Play(Sound.PressFeed);
            if (last.installed > before.installed) audio.Play(Sound.Install);
            if (last.upgrade != before.upgrade || last.press != before.press || last.loader != before.loader)
                audio.Play(Sound.Upgrade);
            if (last.fountain != before.fountain || last.carousel != before.carousel)
                audio.Play(Sound.Restored);
        }
    }
}
