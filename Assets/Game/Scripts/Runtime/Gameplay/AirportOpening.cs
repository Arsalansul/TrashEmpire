using UnityEngine;

namespace TrashEmpire
{
    internal sealed class AirportOpening
    {
        readonly SalvageSession session;
        readonly AirportView view;
        readonly ShiftHud hud;
        readonly ShiftSave save;
        readonly Camera camera;
        readonly PlayerDriver player;
        readonly IGameAudio audio;
        readonly ShiftConfig config;
        Vector3 origin;
        float zoom,time;
        bool playing;

        public AirportOpening(SalvageSession session,AirportView view,ShiftHud hud,ShiftSave save,
            Camera camera,PlayerDriver player,IGameAudio audio,ShiftConfig config)
        {
            this.session=session;
            this.view=view;
            this.hud=hud;
            this.save=save;
            this.camera=camera;
            this.player=player;
            this.audio=audio;
            this.config=config;
        }

        public bool Tick(float dt,bool skip)
        {
            if(!playing){
                if(!session.DeparturePending) return false;
                session.AcknowledgeDeparture();
                save.Flush();
                player.CancelDrag();
                origin=camera.transform.position;
                zoom=camera.orthographicSize;
                playing=true;
                time=0;
                audio.Play(Sound.Restored);
                hud.BeginTour("air.departure",End);
            }
            time+=dt;
            var p=config.salvage;
            float flight=Mathf.Max(0,time-p.cameraSeconds);
            float duration=p.rollSeconds+p.climbSeconds;
            var plane=view.ShowFlight(Mathf.Min(flight,duration));
            if(skip || flight>=duration+p.cameraSeconds){
                End();
                return true;
            }
            float blend=Mathf.SmoothStep(0,1,Mathf.Min(time,duration+2*p.cameraSeconds-time)/p.cameraSeconds);
            var focus=p.Air(p.runwayX,Mathf.Min(8,plane.z-p.airportCenter.y+4));
            var at=focus-camera.transform.forward*config.cameraDistance;
            camera.transform.position=Vector3.Lerp(origin,at,blend);
            camera.orthographicSize=Mathf.Lerp(zoom,p.runwayZoom,blend);
            return true;
        }

        void End()
        {
            if(!playing) return;
            playing=false;
            view.HideFlight();
            camera.transform.position=origin;
            camera.orthographicSize=zoom;
            hud.EndTour();
            player.CancelDrag();
        }
    }
}
