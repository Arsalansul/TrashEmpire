using UnityEngine;
using UnityEngine.InputSystem;

namespace TrashEmpire
{
    // Scene bindings are also populated by the district generator.
    public sealed class CityShift : MonoBehaviour
    {
        public ShiftConfig config;
        public Transform worker, helper;
        public GameObject line, park, barrier;
        public Transform[] plastic, supplies;
        public GameObject[] piles;
        public Vector3 sale, crusher, gate;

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
            model = new ShiftModel(plastic.Length, config);
            field = new BottleField(plastic, supplies, config);
            player = new PlayerDriver(worker, camera, config);
            avatar = new CollectorView(worker, plastic[0], config.backpackCapacity, config);
            var partner = new CollectorView(helper, plastic[0], 1, config);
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

        bool Near(Vector3 point, float radius)
        {
            var d = worker.position - point;
            return d.x * d.x + d.z * d.z < radius * radius;
        }

        void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) hud.TogglePause();
            if (hud.IsOpen) { player.CancelDrag(); return; }
            field.Tick(Time.deltaTime);
            player.Tick(Time.deltaTime, park.activeSelf, hud.JoystickCenter, hud.JoystickRadius);
            TryCollect();
            bool processed = line.activeSelf && Near(crusher, config.crusherRadius);
            bool selling = processed || Near(sale, config.saleRadius);
            if (model.Count > 0 && selling && Time.time >= nextSale)
            {
                model.Sell(processed, false);
                nextSale = Time.time + config.saleInterval;
            }
            if (model.Next == Upgrade.Park && Near(gate, config.gateRadius)) model.Buy(Upgrade.Park);
            if (helper.gameObject.activeSelf) assistant.Tick(Time.deltaTime);
            Guide(selling);
        }

        void TryCollect()
        {
            if (model.Full || Time.time < nextPickup) return;
            var item = field.Nearest(worker.position, config.pickupRadius);
            if (!item) return;
            model.Collect(field.Take(item), false);
            avatar.Pickup();
            nextPickup = Time.time + config.pickupInterval;
        }

        void Guide(bool selling)
        {
            var item = field.Nearest(worker.position, streetOnly: model.Cleaned < model.Total) ?? field.Nearest(worker.position);
            bool deliver = model.Full || !item || (selling && model.Count > 0);
            var target = model.Next == Upgrade.Complete ? new Vector3(0, 0, config.marketTarget)
                : model.Ready ? gate
                : deliver ? (line.activeSelf ? crusher : sale) : item.position;
            hud.Track(player.Stick, target, deliver);
        }
    }
}
