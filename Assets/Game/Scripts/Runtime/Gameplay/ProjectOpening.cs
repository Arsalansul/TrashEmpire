using UnityEngine;

namespace TrashEmpire
{
    internal sealed class ProjectOpening
    {
        readonly Camera camera;
        readonly ProjectView view;
        readonly Playground yard;
        readonly ProjectPlan plan;
        readonly IGameAudio audio;
        readonly Transform actor;
        Vector3 start, close, center;
        Quaternion rotation, closeRotation;
        float zoom, elapsed, targetZoom;
        int opening = -1;
        bool fired;
        public bool Playing => opening>=0;

        [VContainer.Inject]
        public ProjectOpening(Camera camera, ProjectView view, Playground yard, CityShift scene, IGameAudio audio)
        {
            this.camera = camera;
            this.view = view;
            this.yard = yard;
            this.audio = audio;
            plan = scene.config.projects;
            actor = scene.worker;
        }

        public void Begin(int id)
        {
            if (Playing) return;
            opening = id;
            elapsed = 0;
            fired = false;
            start = camera.transform.position;
            rotation = camera.transform.rotation;
            zoom = camera.orthographicSize;
            center = view.Location(id==3 ? 1 : id);
            targetZoom = Mathf.Max(plan.closeSize, (id==1 ? 5.8f : 4.2f)/camera.aspect);
            if (id==3) targetZoom = Mathf.Max(targetZoom,plan.festivalSize);
            closeRotation = Quaternion.Euler(id==2 ? 28f : 39f,rotation.eulerAngles.y,0);
            close = center+Vector3.up*(id==2 || id==3 ? 1.8f : 1)-closeRotation*Vector3.forward*38;
            if (id==0) view.Show(0);
            view.Animate(center,Time.time,id,0,false);
        }

        public bool Tick(float dt,bool skip)
        {
            if (!Playing)
            {
                view.Animate(view.Preview>=0 ? view.Location(view.Preview) : actor.position,Time.time,-1,1,false);
                return false;
            }
            elapsed += dt;
            float reveal = elapsed-plan.approachSeconds;
            float build = Mathf.Clamp01(reveal/plan.revealSeconds);
            float back = (reveal-plan.revealSeconds-plan.applauseSeconds)/plan.returnSeconds;
            float blend = Mathf.SmoothStep(0,1,elapsed/plan.approachSeconds)-Mathf.SmoothStep(0,1,back);
            camera.transform.SetPositionAndRotation(Vector3.Lerp(start,close,blend),Quaternion.Slerp(rotation,closeRotation,blend));
            camera.orthographicSize = Mathf.Lerp(zoom,targetZoom,blend);
            if (opening==2) yard.Spin(dt);
            view.Animate(center,Time.time,opening,build,build>.7f && back<.55f);
            if (!fired && build>=1)
            {
                fired = true;
                view.Burst(opening);
                audio.Play(Sound.Restored);
            }
            if (!skip && back<1) return true;
            camera.transform.SetPositionAndRotation(start,rotation);
            camera.orthographicSize = zoom;
            view.Animate(center,Time.time,-1,1,false);
            if (opening==0) view.Show(-1);
            opening = -1;
            return true;
        }
    }
}
