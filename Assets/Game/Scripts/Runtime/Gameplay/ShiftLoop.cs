using System;
using UnityEngine;
using VContainer.Unity;

namespace TrashEmpire
{
    internal sealed class ShiftLoop : IStartable, ITickable, IDisposable
    {
        readonly CityShift scene;
        readonly ShiftConfig config;
        readonly ShiftModel model;
        readonly BottleField field;
        readonly PlayerDriver player;
        readonly AssistantDriver assistant;
        readonly CollectorView avatar;
        readonly ShiftHud hud;
        readonly IShiftInput input;
        float nextPickup, nextSale;

        [VContainer.Inject]
        public ShiftLoop(CityShift scene, ShiftConfig config, ShiftModel model, BottleField field,
            PlayerDriver player, AssistantDriver assistant, CollectorView avatar, ShiftHud hud, IShiftInput input)
        {
            this.scene = scene;
            this.config = config;
            this.model = model;
            this.field = field;
            this.player = player;
            this.assistant = assistant;
            this.avatar = avatar;
            this.hud = hud;
            this.input = input;
        }

        public void Start()
        {
            model.Changed += Refresh;
            Refresh();
        }

        void Refresh()
        {
            scene.line.SetActive(model.Has(Upgrade.Crusher));
            scene.helper.gameObject.SetActive(model.Has(Upgrade.Assistant));
            scene.park.SetActive(model.Has(Upgrade.Park));
            scene.barrier.SetActive(!scene.park.activeSelf);
            avatar.SetLoad(model.Count, model.Capacity);
            hud.Refresh();
        }

        public void Dispose()
        {
            model.Changed -= Refresh;
        }

        bool Near(Vector3 point, float radius)
        {
            var d = scene.worker.position - point;
            return d.x * d.x + d.z * d.z < radius * radius;
        }

        public void Tick()
        {
            if (input.PausePressed) hud.TogglePause();
            if (hud.IsOpen) { player.CancelDrag(); return; }
            field.Tick(Time.deltaTime);
            player.Tick(Time.deltaTime, scene.park.activeSelf, hud.JoystickCenter, hud.JoystickRadius);
            TryCollect();
            bool processed = scene.line.activeSelf && Near(scene.crusher, config.crusherRadius);
            bool selling = processed || Near(scene.sale, config.saleRadius);
            if (model.Count > 0 && selling && Time.time >= nextSale)
            {
                model.Sell(processed, false);
                nextSale = Time.time + config.saleInterval;
            }
            if (model.Next == Upgrade.Park && Near(scene.gate, config.gateRadius)) model.Buy(Upgrade.Park);
            if (scene.helper.gameObject.activeSelf) assistant.Tick(Time.deltaTime);
            Guide(selling);
        }

        void TryCollect()
        {
            if (model.Full || Time.time < nextPickup) return;
            var item = field.Nearest(scene.worker.position, config.pickupRadius);
            if (!item) return;
            model.Collect(field.Take(item), false);
            avatar.Pickup();
            nextPickup = Time.time + config.pickupInterval;
        }

        void Guide(bool selling)
        {
            var item = field.Nearest(scene.worker.position, streetOnly: model.Cleaned < model.Total) ?? field.Nearest(scene.worker.position);
            bool deliver = model.Full || !item || (selling && model.Count > 0);
            var target = model.Next == Upgrade.Complete ? new Vector3(0, 0, config.marketTarget)
                : model.Ready ? scene.gate
                : deliver ? (scene.line.activeSelf ? scene.crusher : scene.sale) : item.position;
            hud.Track(player.Stick, target, deliver);
        }
    }
}
