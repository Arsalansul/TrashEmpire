using System;
using UnityEngine;

namespace TrashEmpire
{
    [Serializable]
    public sealed class AdPlan
    {
        [Min(0)] public float firstSeconds=300, cooldownSeconds=300;
        [Min(1)] public float timeoutSeconds=120;
        [Min(1)] public int rewardSeconds=180;
        public bool interstitials;
    }

    internal enum AdFormat { Rewarded, Interstitial }
    internal enum AdResult { Rewarded, Closed, Failed, Unavailable, Timeout }

    // Dispatch once on Unity's main thread after closing. Rewarded requires SDK confirmation.
    internal interface IAdAdapter
    {
        string Provider { get; }
        bool Ready(AdFormat format,string placement);
        void Show(AdFormat format,string placement,Action<AdResult> finished);
    }

    internal static class AdBindings
    {
        public static IAdAdapter Create(){
#if (ADS_YANDEX && ADS_ITCH) || (ADS_NONE && (ADS_YANDEX || ADS_ITCH || ADS_TEST)) || (ADS_TEST && (ADS_YANDEX || ADS_ITCH))
#error Select only one ADS provider
#endif
#if ADS_YANDEX
            return new DisabledAds("Yandex");
#elif ADS_ITCH
            return new DisabledAds("itch.io");
#elif UNITY_EDITOR && ADS_TEST
            return new EditorAds();
#else
            return new DisabledAds("None");
#endif
        }
    }

    internal sealed class DisabledAds : IAdAdapter
    {
        public string Provider { get; }
        public DisabledAds(string name)=>Provider=name;
        public bool Ready(AdFormat format,string placement)=>false;
        public void Show(AdFormat format,string placement,Action<AdResult> finished)=>finished(AdResult.Unavailable);
    }

#if UNITY_EDITOR
    internal sealed class EditorAds : IAdAdapter
    {
        public string Provider=>"TEST";
        public bool Ready(AdFormat format,string placement)=>true;
        public void Show(AdFormat format,string placement,Action<AdResult> finished)=>
            finished(format==AdFormat.Rewarded?AdResult.Rewarded:AdResult.Closed);
    }
#endif

    internal sealed class AdService : IDisposable
    {
        const string Walk="store_walk";
        readonly IAdAdapter adapter;
        readonly ShiftModel model;
        readonly ParkSession park;
        readonly ShiftSave save;
        AdPlan Plan=>model.Config.ads;
        BoostState State=>model.Boosts;
        public bool Busy { get; private set; }
        public bool IsTest=>adapter.Provider=="TEST";
        int ticket;
        bool paused, disposed;
        double deadline;
        Action<AdResult> pending;
        public AdService(IAdAdapter adapter,ShiftModel model,ParkSession park,ShiftSave save){
            this.adapter=adapter;
            this.model=model;
            this.park=park;
            this.save=save;
        }

        bool Ready(AdFormat format,string placement)=>!disposed && !Busy && park.Running &&
            State.activeSeconds>=Plan.firstSeconds && State.adCooldown<=0 && adapter.Ready(format,placement);
        public bool CanWalk=>State.walk<=0 && Ready(AdFormat.Rewarded,Walk);
        public void WalkVideo(Action<AdResult> done){
            if(!CanWalk){done(AdResult.Unavailable);return;}
            Start(AdFormat.Rewarded,Walk,done);
        }
        public void Interstitial(string placement,Action<AdResult> done){
            if(!Plan.interstitials || !Ready(AdFormat.Interstitial,placement)){done(AdResult.Unavailable);return;}
            Start(AdFormat.Interstitial,placement,done);
        }

        void Start(AdFormat format,string placement,Action<AdResult> done){
            int current=++ticket;
            save?.Flush();
            Busy=true;
            paused=AudioListener.pause;
            AudioListener.pause=true;
            deadline=Time.realtimeSinceStartupAsDouble+Plan.timeoutSeconds;
            void Finish(AdResult result){
                if(!Busy || current!=ticket) return;
                Release();
                if(result==AdResult.Rewarded && format!=AdFormat.Rewarded) result=AdResult.Closed;
                if(result==AdResult.Closed || result==AdResult.Rewarded){
                    State.adCooldown=Plan.cooldownSeconds;
                    if(result==AdResult.Rewarded) State.Add(0,Plan.rewardSeconds);
                    model.ParkChanged();
                    save?.Flush();
                }
                done(result);
            }
            pending=Finish;
            try { adapter.Show(format,placement,Finish); }
            catch(Exception error){Debug.LogException(error);Finish(AdResult.Failed);}
        }
        public void Tick(){
            if(Busy && Time.realtimeSinceStartupAsDouble>=deadline) pending(AdResult.Timeout);
        }
        void Release(){
            Busy=false;
            pending=null;
            AudioListener.pause=paused;
        }
        public void Dispose(){
            disposed=true;
            if(Busy) Release();
        }
    }
}
