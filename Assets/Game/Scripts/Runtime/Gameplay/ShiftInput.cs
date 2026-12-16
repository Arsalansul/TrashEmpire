using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using System.Collections.Generic;

namespace TrashEmpire
{
    internal interface IShiftInput
    {
        bool PausePressed { get; }
        void CancelDrag();
        Vector2 InputDirection(Vector2 joystickCenter, float radius);
    }

    internal sealed class ShiftInput : IShiftInput
    {
        readonly EventSystem events;
        readonly ShiftConfig config;

        [VContainer.Inject]
        public ShiftInput(EventSystem events, ShiftConfig config)
        {
            this.events = events;
            this.config = config;
        }

        public bool PausePressed => Keyboard.current?.escapeKey.wasPressedThisFrame == true;
        readonly List<RaycastResult> hits = new();
        Vector2 origin;
        bool dragging;
        public void CancelDrag() { dragging = false; }

        public Vector2 InputDirection(Vector2 joystickCenter, float radius)
        {
            var key = Keyboard.current;
            Vector2 move = key == null ? default : new Vector2(
                key.dKey.ReadValue() - key.aKey.ReadValue(),
                key.wKey.ReadValue() - key.sKey.ReadValue());
            var pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame)
            {
                origin = pointer.position.ReadValue();

                hits.Clear();
                if (events) events.RaycastAll(new PointerEventData(events) { position = origin }, hits);
                dragging = hits.Count == 0;
                if (Vector2.Distance(origin, joystickCenter) < radius * config.stickSnap) origin = joystickCenter;
            }
            if (pointer == null || !pointer.press.isPressed) dragging = false;
            if (dragging) move = (pointer.position.ReadValue() - origin) / radius;
            return Vector2.ClampMagnitude(move, 1);
        }
    }
}
