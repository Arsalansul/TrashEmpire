using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using System.Collections.Generic;

namespace TrashEmpire
{
    internal sealed class PlayerDriver
    {
        readonly Transform actor;
        readonly ShiftConfig config;
        readonly CharacterController motor;
        readonly Camera camera;
        readonly List<RaycastResult> hits = new();
        Vector2 origin;
        bool dragging;
        public Vector2 Stick { get; private set; }

        public PlayerDriver(Transform actor, Camera camera, ShiftConfig config)
        {
            this.config = config;
            this.actor = actor;
            this.camera = camera;
            actor.rotation = Quaternion.Euler(0, config.startYaw, 0);
            motor = actor.GetComponent<CharacterController>();
            camera.orthographicSize = config.introZoom;
        }

        public void CancelDrag() { dragging = false; Stick = default; }

        Vector2 InputDirection(Vector2 joystickCenter, float radius)
        {
            var key = Keyboard.current;
            Vector2 move = key == null ? default : new Vector2(
                key.dKey.ReadValue() - key.aKey.ReadValue(),
                key.wKey.ReadValue() - key.sKey.ReadValue());
            var pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame)
            {
                origin = pointer.position.ReadValue();
                var events = EventSystem.current;
                hits.Clear();
                if (events) events.RaycastAll(new PointerEventData(events) { position = origin }, hits);
                dragging = hits.Count == 0;
                if (Vector2.Distance(origin, joystickCenter) < radius * config.stickSnap) origin = joystickCenter;
            }
            if (pointer == null || !pointer.press.isPressed) dragging = false;
            if (dragging) move = (pointer.position.ReadValue() - origin) / radius;
            return Vector2.ClampMagnitude(move, 1);
        }

        public void Tick(float dt, bool parkOpen, Vector2 joystickCenter, float radius)
        {
            Stick = InputDirection(joystickCenter, radius);
            var heading = Quaternion.Euler(0, camera.transform.eulerAngles.y, 0) * new Vector3(Stick.x, 0, Stick.y);
            if (heading.sqrMagnitude > .001f) actor.forward = heading;
            Vector3 p = actor.position;
            Vector3 dest = p + heading * (dt * config.moveSpeed);
            dest.x = Mathf.Clamp(dest.x, -config.halfWidth, config.halfWidth);
            dest.z = Mathf.Clamp(dest.z, config.south, parkOpen ? config.north : config.passageStart);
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
            camera.orthographicSize = Mathf.Lerp(camera.orthographicSize, Mathf.Lerp(config.zoom, config.introZoom, intro), 1 - Mathf.Exp(-config.zoomSpeed * dt));
            var focus = new Vector3(p.x * config.horizontalFollow, config.focusHeight, Mathf.Max(config.focusLimit, p.z + config.focusAhead));
            camera.transform.position = focus - camera.transform.forward * config.cameraDistance;
        }
    }
}
