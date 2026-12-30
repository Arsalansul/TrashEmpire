using UnityEngine;
namespace TrashEmpire
{
    internal sealed class PlayerDriver
    {
        readonly Transform actor;
        readonly ShiftConfig config;
        readonly CharacterController motor;
        readonly Camera camera;
        readonly IShiftInput input;
        readonly Playground yard;
        float lookOffset;
        bool trackingWest;
        public Vector2 Stick { get; private set; }

        [VContainer.Inject]
        public PlayerDriver(Playground yard, CityShift scene, Camera camera, ShiftConfig config, IShiftInput input)
        {
            this.yard = yard;
            this.config = config;
            this.input = input;
            actor = scene.worker;
            this.camera = camera;
            actor.rotation = Quaternion.Euler(0, config.startYaw, 0);
            motor = actor.GetComponent<CharacterController>();
            camera.orthographicSize = config.introZoom;
        }

        public void CancelDrag() { input.CancelDrag(); Stick = default; }

        public void Tick(float dt, Vector2 joystickCenter, float radius)
        {
            Stick = input.InputDirection(joystickCenter, radius);
            var heading = Quaternion.Euler(0, camera.transform.eulerAngles.y, 0) * new Vector3(Stick.x, 0, Stick.y);
            if (heading.sqrMagnitude > .001f) actor.forward = heading;
            Vector3 p = actor.position;
            Vector3 dest = p + heading * (dt * config.moveSpeed * (yard.State.boosts.walk>0 ? config.store.walk : 1));
            var area = config.playground;
            var expansion=config.salvage;
            // Share the market road up to the pedestrian gate beyond the freight turn.
            if (!expansion.Inside(p) && (p.x>config.halfWidth ||
                dest.x>config.halfWidth && Mathf.Abs(p.z-expansion.Entry.z)<=expansion.passage))
            {
                dest.z=Mathf.Clamp(dest.z,expansion.Entry.z-expansion.passage,expansion.Entry.z+expansion.passage);
                if (!yard.State.salvageOpen) dest.x=Mathf.Min(expansion.gateX,dest.x);
                dest.y=config.groundHeight;
                motor.Move(dest-p);
                Follow(dt);
                return;
            }
            if (yard.State.salvageOpen && (expansion.Inside(p) ||
                expansion.Inside(dest) && Mathf.Abs(p.z-expansion.Entry.z)<=expansion.passage))
            {
                dest=expansion.Move(p,dest,yard.State.airportOpen && yard.State.scrapStep is 0 or 5);
                dest.y=config.groundHeight;
                motor.Move(dest-p);
                Follow(dt);
                return;
            }
            float west = area.origin.x - area.halfSize.x;
            float east = area.origin.x + area.halfSize.x;
            dest.x = Mathf.Clamp(dest.x, yard.Active ? west + .4f : -config.halfWidth, config.halfWidth);
            var industry = config.industry;
            float boundary = area.origin.z-area.halfSize.y;
            bool southern = yard.Finished && (dest.z<boundary || p.z<boundary);
            if (southern && dest.x < -config.halfWidth)
            {
                if (dest.x > east)
                {
                    if (Mathf.Abs(p.z-industry.bridgeZ)>industry.bridgeRadius)
                        dest.x = p.x>=-config.halfWidth ? -config.halfWidth : east;
                    else dest.z = Mathf.Clamp(dest.z,industry.bridgeZ-industry.bridgeRadius,industry.bridgeZ+industry.bridgeRadius);
                }
                if ((p.z<boundary)!=(dest.z<boundary) && Mathf.Abs(dest.x-industry.entranceX)>industry.entranceRadius)
                    dest.z = p.z;
                dest.x = Mathf.Max(dest.x,west);
            }
            else if (dest.x < -config.halfWidth)
            {
                if (dest.x > east || dest.x < west)
                {
                    if (Mathf.Abs(p.z-area.origin.z)>area.passageHalfWidth)
                        dest.x = p.x >= -config.halfWidth ? -config.halfWidth : Mathf.Clamp(p.x,west,east);
                    else dest.z = Mathf.Clamp(dest.z,area.origin.z-area.passageHalfWidth,area.origin.z+area.passageHalfWidth);
                }
                else dest.z = Mathf.Clamp(dest.z,area.origin.z-area.halfSize.y,area.origin.z+area.halfSize.y);
            }
            dest.z = Mathf.Clamp(dest.z, yard.Finished && dest.x < -config.halfWidth ? industry.south : config.south, yard.Finished || p.z > config.passageStart ? config.north : config.passageStart);
            // The north passage is narrower than either district.
            if (dest.z > config.passageStart && dest.z < config.passageEnd)
            {
                if (Mathf.Abs(p.x) > config.passageHalfWidth) dest.z = p.z <= config.passageStart ? config.passageStart : config.passageEnd;
                else dest.x = Mathf.Clamp(dest.x, -config.passageHalfWidth, config.passageHalfWidth);
            }
            dest.y = config.groundHeight;
            motor.Move(dest - p);
            Follow(dt);
        }

        public void Follow(float dt)
        {
            Vector3 p = actor.position;
            float intro = Mathf.Clamp01((config.introStart - p.z) / config.introDistance);
            float market = Mathf.InverseLerp(config.passageStart, config.passageEnd, p.z);
            float zoom = Mathf.Lerp(Mathf.Lerp(config.zoom, config.introZoom, intro), config.marketZoom, market);
            camera.orthographicSize = Mathf.Lerp(camera.orthographicSize, zoom, 1 - Mathf.Exp(-config.zoomSpeed * dt));
            float blend = Mathf.InverseLerp(-config.halfWidth, config.playground.origin.x+config.playground.halfSize.x,p.x);
            if (yard.Finished && p.z<config.playground.origin.z-config.playground.halfSize.y && p.x< -config.halfWidth+5)
                blend = Mathf.Max(blend,Mathf.InverseLerp(-config.halfWidth+5,-config.halfWidth,p.x));
            var focus = new Vector3(Mathf.Lerp(p.x*config.horizontalFollow,p.x,Mathf.Max(blend,Mathf.InverseLerp(0,config.halfWidth,p.x))),config.focusHeight,
                Mathf.Lerp(Mathf.Max(yard.Finished ? config.factory.focusLimit : config.focusLimit,p.z+Mathf.Lerp(config.focusAhead,config.marketLookAhead,market)),p.z+config.focusAhead,blend));
            if (config.salvage.Inside(p))
            {
                trackingWest = false;
                camera.transform.position = p + Vector3.forward*config.focusAhead - camera.transform.forward*config.cameraDistance;
                return;
            }
            // Ease towards the playground at the west crossing, then resume normal follow inside.
            var playground = config.playground;
            if (playground.previewRange > 0 && blend < 1)
            {
                var approach = new Vector2(Mathf.Max(0,p.x + config.halfWidth),p.z - playground.origin.z);
                float preview = Mathf.SmoothStep(1,0,approach.magnitude / playground.previewRange);
                focus.x = Mathf.Lerp(focus.x,p.x - playground.previewOffset*(1-blend),preview);
            }
            // Filter the sideways framing change at the gate, without delaying player movement.
            float offset = focus.x - p.x;
            bool west = playground.previewRange > 0 && p.x < -config.halfWidth + playground.previewRange && blend < 1;
            lookOffset = west && trackingWest
                ? Mathf.Lerp(lookOffset, offset, 1 - Mathf.Exp(-10f * dt))
                : offset;
            trackingWest = west;
            if (west)
            {
                float edge = Mathf.Min(-config.halfWidth + playground.previewRange - p.x,
                    p.x - (playground.origin.x + playground.halfSize.x));
                focus.x = Mathf.Lerp(focus.x, p.x + lookOffset, Mathf.SmoothStep(0, 1, edge / 2f));
            }
            camera.transform.position = focus - camera.transform.forward * config.cameraDistance;
        }
    }
}
