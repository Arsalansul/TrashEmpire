using UnityEngine;
using UnityEngine.InputSystem;

namespace TrashEmpire
{
    // Scene bindings are also populated by the district generator.
    public sealed class CityShift : MonoBehaviour
    {
        public Transform worker, helper;
        public GameObject line, park, barrier;
        public Transform[] plastic, supplies;
        public GameObject[] piles;
        public Vector3 sale, backpack, crusher, hire, gate;

        ShiftModel model;
        BottleField field;
        PlayerDriver player;
        AssistantDriver assistant;
        CollectorView avatar;
        ShiftHud hud;
        float nextPickup, nextSale;

        void Start()
        {
            var camera = Camera.main;
            model = new ShiftModel(plastic.Length);
            field = new BottleField(plastic, supplies);
            player = new PlayerDriver(worker, camera);
            avatar = new CollectorView(worker, plastic[0], ShiftModel.MaxCapacity);
            var partner = new CollectorView(helper, plastic[0], 1);
            assistant = new AssistantDriver(helper, partner, field, model, sale);
            hud = new ShiftHud(model, camera, worker);
            model.Changed += Refresh;
            Refresh();
        }

        void Refresh()
        {
            line.SetActive(model.Has(Upgrade.Crusher));
            helper.gameObject.SetActive(model.Has(Upgrade.Assistant));
            park.SetActive(model.Has(Upgrade.Park));
            barrier.SetActive(!park.activeSelf);
            avatar.SetLoad(model.Count, model.Capacity);
            hud.Refresh();
        }

        void OnDestroy()
        {
            if (model != null) model.Changed -= Refresh;
            hud?.Dispose();
        }

        Vector3 Target => model.Next switch
        {
            Upgrade.Backpack => backpack,
            Upgrade.Crusher => crusher,
            Upgrade.Assistant => hire,
            _ => gate
        };

        bool Near(Vector3 point, float radius)
        {
            var d = worker.position - point;
            return d.x * d.x + d.z * d.z < radius * radius;
        }

        void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) hud.TogglePause();
            if (hud.IsOpen) { player.CancelDrag(); return; }
            player.Tick(Time.deltaTime, park.activeSelf, hud.JoystickCenter, hud.JoystickRadius);
            TryCollect();
            bool processed = line.activeSelf && Near(crusher, 2);
            bool selling = processed || Near(sale, 1.12f);
            if (model.Count > 0 && selling && Time.time >= nextSale)
            {
                model.Sell(processed, false);
                nextSale = Time.time + .08f;
            }
            if (model.Ready && Near(Target, 1.6f)) model.Buy(model.Next);
            if (helper.gameObject.activeSelf) assistant.Tick(Time.deltaTime);
            Guide(selling);
        }

        void TryCollect()
        {
            if (model.Full || Time.time < nextPickup) return;
            var item = field.Nearest(worker.position, 1.65f);
            if (!item) return;
            model.Collect(field.Take(item), false);
            avatar.Pickup();
            nextPickup = Time.time + .11f;
        }

        void Guide(bool selling)
        {
            var item = field.Nearest(worker.position);
            bool deliver = model.Full || !item || (selling && model.Count > 0);
            var target = model.Next == Upgrade.Complete ? new Vector3(0, 0, 32)
                : model.Ready ? Target
                : deliver ? (line.activeSelf ? crusher : sale) : item.position;
            hud.Track(player.Stick, target, deliver);
        }
    }
}
