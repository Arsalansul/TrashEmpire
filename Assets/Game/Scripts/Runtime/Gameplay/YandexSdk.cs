using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace TrashEmpire
{
    internal interface IGamePlatform
    {
        string Language { get; }
        bool Paused { get; }
        void Poll();
    }

    internal sealed class LocalPlatform : IGamePlatform
    {
        public string Language => null;
        public bool Paused => false;
        public void Poll() { }
    }

    // Poll on Unity's main thread, after the save and payment ledger have been restored.
    internal sealed class YandexSdk : IGamePlatform
    {
        [Serializable]
        internal sealed class Message
        {
#pragma warning disable CS0649
            public string type, product, price, token, result;
            public int request;
#pragma warning restore CS0649
        }

        public string Language { get; }
        public bool Paused { get; private set; }
        public bool Initialized { get; private set; }
        public bool Recovering { get; private set; }
        public bool OwnershipUnknown { get; private set; }
        public event Action<Message> Received;
        readonly Action<string,string,int> send;
        readonly Func<string> next;
        int sequence;

        internal YandexSdk(bool payments,Action<string,string,int> send,Func<string> next,string language=null)
        {
            Language=language;
            Recovering=payments;
            this.send=send;
            this.next=next;
        }

#if UNITY_WEBGL && !UNITY_EDITOR && (YANDEX || PAY_YANDEX || ADS_YANDEX)
        [DllImport("__Internal")] static extern string TE_YandexLanguage();
        [DllImport("__Internal")] static extern void TE_YandexInit(int payments);
        [DllImport("__Internal")] static extern string TE_YandexNext();
        [DllImport("__Internal")] static extern void TE_YandexCall(string command,string argument,int request);

        public static YandexSdk Start(bool payments)
        {
            TE_YandexInit(payments ? 1 : 0);
            return new YandexSdk(payments,TE_YandexCall,TE_YandexNext,TE_YandexLanguage());
        }
#endif

        public int Send(string command,string value="")
        {
            int request=++sequence;
            send(command,value,request);
            return request;
        }

        public void Poll()
        {
            string json;
            while(!string.IsNullOrEmpty(json=next())){
                var message=JsonUtility.FromJson<Message>(json);
                switch(message.type){
                    case "initialized": Initialized=true; Send("ready"); break;
                    case "pause": Paused=true; break;
                    case "resume": Paused=false; break;
                    case "catalog": Recovering=false; OwnershipUnknown=false; break;
                    case "unavailable": OwnershipUnknown=Recovering; Recovering=false; break;
                }
                Received?.Invoke(message);
            }
        }
    }

    internal sealed class YandexAds : IAdAdapter
    {
        readonly YandexSdk sdk;
        int current;
        Action<AdResult> pending;
        public YandexAds(YandexSdk sdk)
        {
            this.sdk=sdk;
            sdk.Received+=Receive;
        }

        public string Provider=>"yandex";
        public bool SupportsInterstitials=>sdk.Initialized && !sdk.Recovering && !sdk.OwnershipUnknown;
        public bool Ready(AdFormat format,string placement)=>sdk.Initialized && !sdk.Paused &&
            (format==AdFormat.Rewarded || SupportsInterstitials);

        public void Show(AdFormat format,string placement,Action<AdResult> finished)
        {
            if(!Ready(format,placement)){ finished(AdResult.Unavailable); return; }
            current=sdk.Send(format==AdFormat.Rewarded ? "video" : "interstitial",placement);
            pending=finished;
        }

        void Receive(YandexSdk.Message message)
        {
            if(message.type!="ad" || message.request!=current) return;
            var done=pending;
            pending=null;
            done?.Invoke(message.result switch {
                "rewarded"=>AdResult.Rewarded, "closed"=>AdResult.Closed,
                "unavailable"=>AdResult.Unavailable, _=>AdResult.Failed
            });
        }
    }

    internal sealed class YandexPayments : IPaymentAdapter
    {
        readonly YandexSdk sdk;
        readonly StorePlan plan;
        readonly Dictionary<string,string> prices=new();
        Action<Receipt> recover;
        Action<PurchaseResult,Receipt> pending;
        int current;
        public string Provider=>"yandex";

        public YandexPayments(YandexSdk sdk,StorePlan plan)
        {
            this.sdk=sdk;
            this.plan=plan;
            sdk.Received+=Receive;
        }

        public bool LoadingCatalog=>sdk.Recovering;
        public string Price(string product)=>!sdk.Recovering && !string.IsNullOrEmpty(product) &&
            prices.TryGetValue(product,out var price) ? price : null;

        public void Recover(Action<Receipt> outstanding)=>recover=outstanding;
        public void Buy(string product,Action<PurchaseResult,Receipt> complete)
        {
            if(pending!=null){ complete(PurchaseResult.Busy,default); return; }
            if(sdk.Paused || string.IsNullOrEmpty(Price(product))){ complete(PurchaseResult.Unavailable,default); return; }
            current=sdk.Send("buy",product);
            pending=complete;
        }

        void Receive(YandexSdk.Message message)
        {
            switch(message.type){
                case "price":
                    if(!string.IsNullOrEmpty(message.product)) prices[message.product]=message.price;
                    return;
                case "owned":
                    recover?.Invoke(new Receipt(message.product,message.token));
                    return;
                case "bought": case "cancelled": case "failed":
                    if(message.request!=current || pending==null) return;
                    var done=pending;
                    pending=null;
                    done(message.type=="bought" ? PurchaseResult.Granted :
                        message.type=="cancelled" ? PurchaseResult.Cancelled : PurchaseResult.Failed,
                        new Receipt(message.product,message.token));
                    return;
            }
        }

        public void Acknowledge(Receipt receipt)
        {
            if(receipt.Product==plan.purseId || receipt.Product==plan.safeId)
                sdk.Send("consume",receipt.Token);
        }
    }
}
