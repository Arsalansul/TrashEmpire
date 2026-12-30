using System;
using System.IO;
using UnityEngine;

namespace TrashEmpire
{
    internal interface ITimeProvider
    {
        long UnixSeconds { get; }
    }

    internal sealed class SystemTimeProvider : ITimeProvider
    {
        public long UnixSeconds => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }

    internal interface IApplicationLifecycle
    {
        bool Active { get; }
        event Action<bool> ActiveChanged;
        event Action Quitting;
    }

    internal sealed class UnityLifecycle : IApplicationLifecycle
    {
        public bool Active { get; private set; } = true;
        public event Action<bool> ActiveChanged;
        public event Action Quitting;

        internal void SetActive(bool active)
        {
            if (Active == active) return;
            Active = active;
            ActiveChanged?.Invoke(active);
        }

        internal void Quit() => Quitting?.Invoke();
    }

    [Serializable]
    internal sealed class BinSave
    {
        public bool[] occupied;
        public float remaining;
    }

    [Serializable]
    internal sealed class ShiftSnapshot
    {
        public int[] equipment;
        public bool hasVolume;
        public float musicGain, effectsGain;
        public Lessons lessons;
        public bool industrialRoute;
        public ResidentState residents;

        internal void UpgradeMap(ShiftConfig config)
        {
            if (residents?.districts?.Length == 4)
            {
                Array.Resize(ref residents.districts,ResidentState.Areas);
                residents.districts[4] = new Neighborhood();
            }
            if (industrialRoute || workshop?.factory == null) return;
            industrialRoute = true;
            var factory = workshop.factory;
            factory.workerPosition = Vector3.zero;
            factory.waypoint = 0;
            var trip = factory.delivery;
            if (trip == null) return;
            var route = config.delivery;
            // Resume a legacy trip at its departure terminal, retaining cargo and payments.
            bool north = trip.phase is Trip.Returning or Trip.Unloading;
            int origin = north ? route.route.Length-1 : 0;
            trip.position = route.Point(origin);
            trip.waypoint = origin+(north ? -1 : 1);
            trip.yaw = Quaternion.LookRotation(route.Point(trip.waypoint)-trip.position).eulerAngles.y;
            if (trip.phase == Trip.Loading || trip.Driving) player = route.boarding;
        }
        public Upgrade next;
        public int cash, paid, count, completed, sold, input, output;
        public float progress, elapsed, delivery;
        public bool processed, returning, glass;
        public int assistantLoad, assistantStep, assistantGate;
        public Kiosk assistantRoute;
        public Cargo assistantCargo;
        public bool shiftFinished, resultsSeen, fullTimer;
        public ParkState park;
        public Workshop workshop;
        public int[] marketRemoved; // Legacy counts per stack.
        public bool[] marketCollected;
        public int[] contents;
        public Cargo cargo;
        public PickupBlock blocked;
        public Vector3 player, helper;
        public bool[] street;
        public BinSave[] bins;
    }

    internal sealed class ShiftSave : IDisposable
    {
        readonly CityUpkeep upkeep;
        public bool Suspended { get; private set; }
        readonly IApplicationLifecycle lifecycle;
        readonly ISaveStorage storage;
        readonly ParkSession park;
        readonly MarketSession market;
        readonly Playground yard;
        readonly CityShift city;
        readonly BottleField field;
        readonly AssistantDriver assistant;
        readonly ShiftModel model;
        System.Threading.Tasks.Task pendingWrite;
        bool active, dirty;
        float timer;

        [VContainer.Inject]
        public ShiftSave(CityUpkeep upkeep, MarketSession market, Playground yard, ParkSession park, ISaveStorage storage, IApplicationLifecycle lifecycle, CityShift city, BottleField field, AssistantDriver assistant, ShiftModel model)
        {
            this.upkeep = upkeep;
            this.market = market;
            this.yard = yard;
            this.park = park;
            this.storage = storage;
            this.lifecycle = lifecycle;
            this.city = city;
            this.field = field;
            this.assistant = assistant;
            this.model = model;
        }

        public void Start()
        {
            ShiftSnapshot state = null;
            bool Compatible(string json)
            {
                if (string.IsNullOrEmpty(json)) return false;
                try { state = JsonUtility.FromJson<ShiftSnapshot>(json); }
                catch (ArgumentException) { return false; }
                return state != null && field.Compatible(state) && model.Compatible(state);
            }

            if (storage.Read(CityStorage.Progress, Compatible) != null)
            {
                state.UpgradeMap(city.config);
                field.Restore(state);
                if (state.residents?.districts?.Length == ResidentState.Areas &&
                    Array.TrueForAll(state.residents.districts, d => d != null))
                    model.Residents = state.residents;
                model.Restore(state);
                park.Restore(state.park);
                yard.Restore(state.workshop);
                market.Restore(state.marketRemoved, state.marketCollected);
                var motor = city.worker.GetComponent<CharacterController>();
                motor.enabled = false;
                city.worker.position = yard.State.salvageOpen ? city.config.salvage.RelocateLegacy(state.player) : state.player;
                motor.enabled = true;
                city.helper.position = state.helper;
                assistant.Restore(state.returning, state.assistantLoad, state.assistantStep, state.assistantCargo,
                    state.assistantGate, state.assistantRoute);
            }
            active = true;
            upkeep.Resume(upkeep.Now, field);
            Flush();
            upkeep.Serviced += Flush;
            model.Changed += MarkDirty;
            lifecycle.ActiveChanged += Focus;
            lifecycle.Quitting += Flush;
            Suspended = !lifecycle.Active;
        }

        void MarkDirty() => dirty = true;
        void Focus(bool focused)
        {
            if (focused != Suspended) return;
            if (!focused)
            {
                Flush();
                Suspended = true;
                return;
            }
            Suspended = false;
            upkeep.Resume(upkeep.Now, field);
            Flush();
        }

        public void Tick(float dt)
        {
            if (storage is AndroidSaveStorage)
            {
                // Menu ticks can pass zero even after an upgrade or purchase.
                timer += Time.unscaledDeltaTime;
                if ((dirty || dt > 0) && timer >= city.config.district.autosaveSeconds &&
                    (pendingWrite == null || pendingWrite.IsCompleted))
                    TryFlush(true);
                return;
            }
            timer += dt;
            if (dirty || timer >= city.config.district.autosaveSeconds) Flush();
        }

        public void Flush() => TryFlush();

        internal bool TryFlush() => TryFlush(false);

        bool TryFlush(bool background)
        {
            if (Suspended || !active || !city || !city.worker || !city.helper) return false;
            var state = model.Capture();
            state.industrialRoute = true;
            state.residents = model.Residents;
            state.residents.utc = Math.Max(state.residents.utc, upkeep.Now);
            state.park = park.Capture();
            state.workshop = yard.State;
            state.marketCollected = market.Capture();
            state.player = city.worker.position;
            state.helper = city.helper.position;
            state.returning = assistant.Returning;
            state.assistantLoad = assistant.Load;
            state.assistantCargo = assistant.LoadKind;
            state.assistantStep = assistant.ReturnStep;
            state.assistantGate = assistant.GateStep;
            state.assistantRoute = assistant.Route;
            field.Capture(state);
            // Only immutable JSON leaves the Unity thread. Critical writes wait for
            // the previous rename before touching the same .tmp and .bak files.
            if (pendingWrite != null)
            {
                try { pendingWrite.GetAwaiter().GetResult(); }
                catch (Exception e) { Debug.LogWarning("Previous autosave failed. " + e.Message); }
                pendingWrite = null;
            }
            try
            {
                string json = JsonUtility.ToJson(state);
                if (background)
                    pendingWrite = System.Threading.Tasks.Task.Run(() => storage.Write(CityStorage.Progress, json));
                else storage.Write(CityStorage.Progress, json);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException)
            {
                Debug.LogWarning("Progress write failed. Retrying at next autosave. " + e.Message);
                dirty = false;
                timer = 0;
                return false;
            }
            dirty = false;
            timer = 0;
            return true;
        }

        public void Dispose()
        {
            Flush();
            active = false;
            upkeep.Serviced -= Flush;
            model.Changed -= MarkDirty;
            lifecycle.ActiveChanged -= Focus;
            lifecycle.Quitting -= Flush;
        }
    }
}
