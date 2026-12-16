using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using System.Collections.Generic;

namespace TrashEmpire
{
    internal sealed class PlayerDriver
    {
        readonly Transform actor;
        readonly CharacterController motor;
        readonly Camera camera;
        readonly List<RaycastResult> hits = new();
        Vector2 origin;
        bool dragging;
        public Vector2 Stick { get; private set; }

        public PlayerDriver(Transform actor, Camera camera)
        {
            this.actor = actor;
            this.camera = camera;
            actor.rotation = Quaternion.Euler(0, 145, 0);
            motor = actor.GetComponent<CharacterController>();
            camera.orthographicSize = 14.25f;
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
                if (Vector2.Distance(origin, joystickCenter) < radius * 1.7f) origin = joystickCenter;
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
            Vector3 dest = p + heading * (dt * 6);
            dest.x = Mathf.Clamp(dest.x, -20, 20);
            dest.z = Mathf.Clamp(dest.z, -17, parkOpen ? 60 : 16);
            // The north passage is narrower than either district.
            if (dest.z > 16 && dest.z < 27)
            {
                if (Mathf.Abs(p.x) > 1.8f) dest.z = p.z <= 16 ? 16 : 27;
                else dest.x = Mathf.Clamp(dest.x, -1.8f, 1.8f);
            }
            dest.y = .09f;
            motor.Move(dest - p);
            Follow(dt);
        }

        public void Follow(float dt)
        {
            Vector3 p = actor.position;
            float intro = Mathf.Clamp01((-p.z - 10) / 6f);
            camera.orthographicSize = Mathf.Lerp(camera.orthographicSize, 10.4f + 3.85f * intro, 1 - Mathf.Exp(-4 * dt));
            var focus = new Vector3(p.x * .71f, 1, Mathf.Max(-2, p.z + 1));
            camera.transform.position = focus - camera.transform.forward * 34;
        }
    }
}
