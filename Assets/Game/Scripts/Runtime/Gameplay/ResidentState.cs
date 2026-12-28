using System;
using UnityEngine;

namespace TrashEmpire
{
    [Serializable]
    internal sealed class Neighborhood
    {
        public bool broken, ruined;
        public float brokenSeconds, rebuildWork;
        // One outstanding repair per district. Old saves with broken=true keep their original target.
        public bool amenityBroken, enterpriseNext;
        public bool AmenityDown => broken && amenityBroken;
        public bool EnterpriseDown => broken && !amenityBroken;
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

        public bool Sweep(int mask)
        {
            if ((litter & mask) == 0) return false;
            litter &= ~mask;
            overflow = 0;
            return true;
        }

        public void Repair(ResidentPlan p)
        {
            broken = amenityBroken = ruined = false;
            brokenSeconds = rebuildWork = 0;
            protection = p.protectionSeconds;
            anger = Mathf.Min(anger, p.afterIncident);
        }

        void ApplyRate(ResidentPlan p, float seconds, float growth, float recovery, bool activePlay)
        {
            float rate = p.AngerRate(Count,activePlay);
            if (rate <= 0) {
                float relief=-rate*recovery*seconds/60f;
                if(activePlay){
                    RecoverTo(p.warning,p.criticalRecovery,ref relief);
                    RecoverTo(Mathf.Min(p.earlyUntil,p.warning),p.middleRecovery,ref relief);
                }
                anger=Mathf.Max(0,anger-relief);
                return;
            }
            if (!activePlay) return;
            // Consume base pressure separately in each band even on long frames.
            float pressure = rate * growth * seconds / 60f;
            Band(Mathf.Min(p.earlyUntil,p.warning),p.earlyRate,ref pressure);
            Band(p.warning,p.middleRate,ref pressure);
            Band(p.critical,p.lateRate,ref pressure);
        }

        void RecoverTo(float limit,float multiplier,ref float relief)
        {
            if(anger<=limit || relief<=0) return;
            float needed=(anger-limit)/multiplier;
            if(relief>=needed){ anger=limit; relief-=needed; }
            else { anger-=relief*multiplier; relief=0; }
        }

        void Band(float limit,float multiplier,ref float pressure)
        {
            if (anger>=limit || pressure<=0) return;
            float needed=(limit-anger)/multiplier;
            if (pressure>=needed) { anger=limit; pressure-=needed; }
            else { anger+=pressure*multiplier; pressure=0; }
        }

        // Active play uses each fill level for its exact duration. Only offline
        // simulation uses the returned seconds of overflow after the grace period.
        public float Accumulate(ResidentPlan p, float seconds, int allowed = -1, bool activePlay = false, float growth = 1f, float recovery = 1f)
        {
            int full = (1 << p.litterSlots) - 1;
            litter &= full;
            int available = full & allowed;
            while ((litter & available) != available)
            {
                float wait = Mathf.Max(0, p.litterSeconds - spawn);
                if (activePlay || recovery>1) ApplyRate(p, Mathf.Min(seconds, wait), growth,recovery,activePlay);
                if (seconds < wait) { spawn += seconds; return 0; }
                seconds -= wait;
                spawn = 0;
                cursor %= p.litterSlots;
                while (((available & ~litter) & (1 << cursor)) == 0)
                    cursor = (cursor+1) % p.litterSlots;
                litter |= 1 << cursor;
                cursor = (cursor+1) % p.litterSlots;
            }
            if (activePlay || recovery>1) ApplyRate(p, seconds, growth,recovery,activePlay);
            if (litter != full) return 0;
            float grace = Mathf.Max(0, p.overflowDelay - overflow);
            overflow = Mathf.Min(p.overflowDelay, overflow + seconds);
            return Mathf.Max(0, seconds - grace);
        }
    }

    [Serializable]
    internal sealed class ResidentState
    {
        public const int Areas = 5;
        public Neighborhood[] districts = { new(), new(), new(), new(), new() };
        public float returnGrace, helperTime;
        public long utc;
        public int patrol;

        public bool HasBonus(int area, int amenities) =>
            (amenities & (1 << area)) != 0 && (area == 1 ? !districts[area].broken : !districts[area].AmenityDown);

        float Growth(ResidentPlan p,int area,int amenities) =>
            HasBonus(area,amenities) ? 1f-p.amenityReduction/100f : 1f;

        public bool TargetsAmenity(int area,int amenities) =>
            area is 2 or 3 && HasBonus(area,amenities) && !districts[area].enterpriseNext;

        public bool Advance(ResidentPlan p, int unlocked, float dt, Func<int,bool> ready = null, int amenities = 0, float recovery = 1f)
        {
            float decayTime=Mathf.Max(0,dt-returnGrace);
            returnGrace = Mathf.Max(0, returnGrace - dt);
            bool incident = false;
            for (int i = 0; i < unlocked; i++)
            {
                var d = districts[i];
                d.protection = Mathf.Max(0, d.protection - dt);
                d.Accumulate(p, dt, activePlay: true, growth: Growth(p,i,amenities), recovery: recovery);
                if (d.broken) {
                    if (!d.ruined && (d.brokenSeconds+=decayTime)>=p.collapseSeconds) {
                        d.ruined=true;
                        incident=true;
                    }
                    continue;
                }
                if (p.AngerRate(d.Count) <= 0) continue;
                if (returnGrace > 0 || d.protection > 0 || d.anger < p.critical) continue;
                if (ready != null && !ready(i)) continue;
                d.anger = p.afterIncident;
                d.amenityBroken = TargetsAmenity(i,amenities);
                d.enterpriseNext = d.amenityBroken;
                d.broken = incident = true;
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
        public int Away(ResidentPlan p, int unlocked, int seconds, bool hired, Action<Cargo> sell = null, int amenities = 0, float recovery = 1f, float helperSpeed = 1f)
        {
            if (unlocked == 0 || seconds <= 0) return 0;
            var pressure = new float[unlocked];
            int collected = 0;
            float interval=Mathf.Max(1f,p.helperSeconds/Mathf.Max(1f,helperSpeed));
            float elapsed = 0;
            while (elapsed < seconds)
            {
                float step = hired ? Mathf.Min(seconds - elapsed, Mathf.Max(0, interval - helperTime)) : seconds - elapsed;
                for (int i = 0; i < unlocked; i++)
                {
                    float dirty = districts[i].Accumulate(p, step, recovery: recovery);
                    pressure[i] += Mathf.Clamp(elapsed + step - p.safeMinutes * 60, 0, dirty);
                }
                elapsed += step;
                if (!hired) break;
                helperTime += step;
                if (helperTime < interval) break;
                helperTime = 0;
                for (int n = 0; n < unlocked; n++)
                {
                    var d = districts[patrol % unlocked];
                    patrol = (patrol + 1) % unlocked;
                    if (d.litter == 0) continue;
                    int slot = 0;
                    while ((d.litter & (1 << slot)) == 0) slot++;
                    d.Sweep(1 << slot);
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
                    d.anger = Mathf.Min(limit, d.anger + Mathf.Min(p.maxIncrease, pressure[i]*p.angerPerHour*Growth(p,i,amenities)/3600));
            }
            if (seconds >= p.reportSeconds) returnGrace = Mathf.Max(returnGrace, p.returnProtection);
            return collected;
        }
    }
}
