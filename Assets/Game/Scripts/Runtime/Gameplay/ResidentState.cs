using System;
using UnityEngine;

namespace TrashEmpire
{
    [Serializable]
    internal sealed class Neighborhood
    {
        public bool broken;
        public float anger, protection, overflow, spawn;
        public int litter, cursor;
        public int Count
        {
            get
            {
                int n = 0;
                for (int bits = litter; bits != 0; bits &= bits - 1) n++;
                return n;
            }
        }

        public bool Sweep(ResidentPlan p, int mask, bool patrol = false)
        {
            int before = Count;
            litter &= ~mask;
            int removed = before - Count;
            if (removed == 0) return false;
            overflow = 0;
            // A patrol prevents overflow. Only deliberate cleanup resolves complaints.
            if (!patrol) anger = Mathf.Max(0, anger - removed*p.reliefPerItem - (litter == 0 ? p.cleanBonus : 0));
            return true;
        }

        public void Repair(ResidentPlan p)
        {
            broken = false;
            protection = p.protectionSeconds;
            anger = Mathf.Min(anger, p.afterIncident);
        }

        void ApplyRate(ResidentPlan p, float seconds)
        {
            anger = Mathf.Clamp(anger + p.AngerRate(Count) * seconds / 60f, 0, 100);
        }

        // Active play uses each fill level for its exact duration. Only offline
        // simulation uses the returned seconds of overflow after the grace period.
        public float Accumulate(ResidentPlan p, float seconds, int allowed = -1, bool activePlay = false)
        {
            int full = (1 << p.litterSlots) - 1;
            litter &= full;
            int available = full & allowed;
            while ((litter & available) != available)
            {
                float wait = Mathf.Max(0, p.litterSeconds - spawn);
                if (activePlay) ApplyRate(p, Mathf.Min(seconds, wait));
                if (seconds < wait) { spawn += seconds; return 0; }
                seconds -= wait;
                spawn = 0;
                cursor %= p.litterSlots;
                while (((available & ~litter) & (1 << cursor)) == 0)
                    cursor = (cursor+1) % p.litterSlots;
                litter |= 1 << cursor;
                cursor = (cursor+1) % p.litterSlots;
            }
            if (activePlay) ApplyRate(p, seconds);
            if (litter != full) return 0;
            float grace = Mathf.Max(0, p.overflowDelay - overflow);
            overflow = Mathf.Min(p.overflowDelay, overflow + seconds);
            return Mathf.Max(0, seconds - grace);
        }
    }

    [Serializable]
    internal sealed class ResidentState
    {
        public const int Areas = 4;
        public Neighborhood[] districts = { new(), new(), new(), new() };
        public float cooldown, helperTime;
        public long utc;
        public int patrol;

        public bool Advance(ResidentPlan p, int unlocked, float dt, Func<int,bool> ready = null)
        {
            cooldown = Mathf.Max(0, cooldown - dt);
            bool incident = false;
            for (int i = 0; i < unlocked; i++)
            {
                var d = districts[i];
                d.protection = Mathf.Max(0, d.protection - dt);
                d.Accumulate(p, dt, activePlay: true);
                if (p.AngerRate(d.Count) <= 0) continue;
                if (incident || cooldown > 0 || d.protection > 0 || d.broken || d.anger < p.critical) continue;
                if (ready != null && !ready(i)) continue;
                d.anger = p.afterIncident;
                d.broken = incident = true;
                cooldown = p.cityCooldown;
            }
            return incident;
        }

        public int Elapsed(ResidentPlan p, long now)
        {
            long previous = utc;
            utc = Math.Max(utc, now);
            return previous <= 0 || previous >= now ? 0 : (int)Math.Min(now - previous, p.maxHours * 3600L);
        }

        // Simulate patrols in chronological order. Complexity is bounded by the absence cap.
        public int Away(ResidentPlan p, int unlocked, int seconds, bool hired, Action<Cargo> sell = null)
        {
            if (unlocked == 0 || seconds <= 0) return 0;
            var pressure = new float[unlocked];
            int collected = 0;
            float elapsed = 0;
            while (elapsed < seconds)
            {
                float step = hired ? Mathf.Min(seconds - elapsed, Mathf.Max(0, p.helperSeconds - helperTime)) : seconds - elapsed;
                for (int i = 0; i < unlocked; i++)
                {
                    float dirty = districts[i].Accumulate(p, step);
                    pressure[i] += Mathf.Clamp(elapsed + step - p.safeMinutes * 60, 0, dirty);
                }
                elapsed += step;
                if (!hired) break;
                helperTime += step;
                if (helperTime < p.helperSeconds) break;
                helperTime = 0;
                for (int n = 0; n < unlocked; n++)
                {
                    var d = districts[patrol % unlocked];
                    patrol = (patrol + 1) % unlocked;
                    if (d.litter == 0) continue;
                    int slot = 0;
                    while ((d.litter & (1 << slot)) == 0) slot++;
                    d.Sweep(p, 1 << slot, patrol: true);
                    sell?.Invoke(p.Kind(slot));
                    collected++;
                    break;
                }
            }
            for (int i = 0; i < unlocked; i++)
            {
                var d = districts[i];
                float limit = Mathf.Min(p.offlineLimit, p.critical);
                if (d.anger < limit)
                    d.anger = Mathf.Min(limit, d.anger + Mathf.Min(p.maxIncrease, pressure[i]*p.angerPerHour/3600));
            }
            if (seconds >= p.reportSeconds) cooldown = Mathf.Max(cooldown, p.returnProtection);
            return collected;
        }
    }
}
