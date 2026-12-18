using UnityEngine;

namespace TrashEmpire
{
    internal sealed class ShiftFinale
    {
        readonly Camera camera;
        readonly ShiftHud hud;
        readonly ShiftModel model;
        readonly ShiftSave save;
        readonly PlayerDriver player;
        readonly IGameAudio audio;
        readonly FactorySession factory;
        readonly MarketSession market;
        readonly Playground yard;
        readonly ParkSession park;
        readonly DeliverySession delivery;
        readonly ShiftConfig config;
        FinalePlan Plan => config.finale;
        readonly Vector3[] focus;
        readonly float[] sizes;
        readonly string[] captions = { "end.market", "end.park", "end.ride", "end.city" };
        int shot;
        float time;
        bool showing, summary;
        Vector3 start;
        float startSize;

        [VContainer.Inject]
        public ShiftFinale(Camera camera, ShiftHud hud, ShiftModel model, ShiftSave save, PlayerDriver player,
            IGameAudio audio, FactorySession factory, MarketSession market, Playground yard, ParkSession park,
            DeliverySession delivery, ShiftConfig config)
        {
            this.camera = camera;
            this.hud = hud;
            this.model = model;
            this.save = save;
            this.player = player;
            this.audio = audio;
            this.factory = factory;
            this.market = market;
            this.yard = yard;
            this.park = park;
            this.delivery = delivery;
            this.config = config;
            Vector3 At(Vector2 pos) => new(pos.x,config.focusHeight,pos.y);
            focus = new[] { At(Plan.market), At(Plan.park), config.playground.origin + Vector3.up * config.focusHeight,
                new Vector3(0,config.focusHeight,config.focusLimit) };
            sizes = new[] { Plan.marketSize,Plan.parkSize,Plan.playgroundSize,config.introZoom };
        }

        bool Complete => !delivery.Driving && factory.Open && delivery.State.completed > 0 &&
            model.Cleaned == model.Total && park.Running && park.Clean == park.Total &&
            yard.Finished && market.Clear;

        public bool Tick(float dt)
        {
            if (model.ResultsSeen) return false;
            if (!showing)
            {
                if (!model.Finished && !Complete) return false;
                model.Finish();
                save.Flush();
                player.CancelDrag();
                showing = true;
                start = camera.transform.position;
                startSize = camera.orthographicSize;
                hud.BeginTour(captions[0],ShowSummary);
            }
            if (summary) return true;
            time += dt;
            float blend = Mathf.SmoothStep(0,1,time/Plan.travelSeconds);
            camera.transform.position = Vector3.Lerp(start,Position(shot),blend);
            camera.orthographicSize = Mathf.Lerp(startSize,sizes[shot],blend);
            if (time < Plan.travelSeconds+Plan.holdSeconds) return true;
            time = 0;
            start = camera.transform.position;
            startSize = camera.orthographicSize;
            if (++shot == focus.Length) ShowSummary();
            else hud.Caption(captions[shot]);
            return true;
        }

        Vector3 Position(int index) => focus[index] - camera.transform.forward * config.cameraDistance;

        void ShowSummary()
        {
            if (summary) return;
            summary = true;
            camera.transform.position = Position(focus.Length-1);
            camera.orthographicSize = config.introZoom;
            audio.Play(Sound.Restored);
            int cleaned = model.Total + park.Total + yard.Total + market.Total;
            hud.ShowResults(cleaned,Continue);
        }

        void Continue()
        {
            hud.EndTour();
            model.AcknowledgeResults();
            save.Flush();
            player.CancelDrag();
            player.Follow(1);
        }
    }
}
