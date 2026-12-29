using System;
using System.Collections.Generic;

namespace TrashEmpire
{
    internal enum PurchaseResult { Granted, Cancelled, Unavailable, Failed, Duplicate, Busy }
    internal readonly struct Receipt
    {
        public readonly string Product, Token;
        public Receipt(string product,string token){ Product=product; Token=token; }
    }

    // Providers supply localized prices and only return verified receipts on the Unity thread.
    internal interface IPaymentAdapter
    {
        string Provider { get; }
        string Price(string product);
        void Buy(string product,Action<PurchaseResult,Receipt> complete);
        // Include owned permanent items at launch, even after a local save reset.
        void Recover(Action<Receipt> outstanding);
        // Only consume consumable SKUs. Permanent entitlements stay owned on the platform.
        void Acknowledge(Receipt receipt);
    }

    internal class DisabledPayments : IPaymentAdapter
    {
        public virtual string Provider=>"none";
        public virtual string Price(string product)=>null;
        public virtual void Buy(string product,Action<PurchaseResult,Receipt> complete)
            =>complete(PurchaseResult.Unavailable,default);
        public virtual void Recover(Action<Receipt> outstanding){}
        public virtual void Acknowledge(Receipt receipt){}
    }
    internal sealed class YandexPayments : DisabledPayments { public override string Provider=>"yandex"; }
    internal sealed class ItchPayments : DisabledPayments { public override string Provider=>"itch"; }

#if UNITY_EDITOR
    internal sealed class EditorPayments : DisabledPayments
    {
        public override string Provider=>"editor";
        public override string Price(string product)=>"TEST";
        public override void Buy(string product,Action<PurchaseResult,Receipt> complete)
            =>complete(PurchaseResult.Granted,new Receipt(product,Guid.NewGuid().ToString("N")));
    }
#endif
    internal static class PaymentBindings
    {
        public static IPaymentAdapter Create()
        {
#if (YANDEX && ITCH) || (PAY_YANDEX && PAY_ITCH)
#error Select only one payment provider
#endif
#if PAY_NONE
            return new DisabledPayments();
#elif PAY_YANDEX
            return new YandexPayments();
#elif PAY_ITCH
            return new ItchPayments();
#elif YANDEX
            return new YandexPayments();
#elif ITCH
            return new ItchPayments();
#elif UNITY_EDITOR
            return new EditorPayments();
#else
            return new DisabledPayments();
#endif
        }
    }

    internal interface IPurchaseInventory
    {
        bool Grant(string product);
    }

    internal sealed class Payments
    {
        readonly IPaymentAdapter adapter;
        readonly Playground yard;
        readonly ShiftSave save;
        public bool Busy { get; private set; }
        public string Price(string id)=>adapter.Price(id);
        public Payments(IPaymentAdapter adapter,Playground yard,ShiftSave save)
        {
            this.adapter=adapter;
            this.yard=yard;
            this.save=save;
        }

        internal PurchaseResult Apply(Receipt receipt,IPurchaseInventory inventory)
        {
            if(string.IsNullOrWhiteSpace(receipt.Token) || string.IsNullOrEmpty(receipt.Product))
                return PurchaseResult.Failed;
            var ledger=yard.State.purchaseTokens??=new List<string>();
            string key=adapter.Provider+"/"+receipt.Token;
            bool duplicate=ledger.Contains(key);
            if(!duplicate){
                if(!inventory.Grant(receipt.Product)) return PurchaseResult.Failed;
                ledger.Add(key);
            }
            if(save!=null && !save.Suspended){
                save.Flush();
                adapter.Acknowledge(receipt);
            }
            return duplicate ? PurchaseResult.Duplicate : PurchaseResult.Granted;
        }

        public void Recover(IPurchaseInventory inventory)
            =>adapter.Recover(receipt=>Apply(receipt,inventory));

        public void Buy(string id,IPurchaseInventory inventory,Action<PurchaseResult> done)
        {
            if(Busy){ done(PurchaseResult.Busy); return; }
            if(string.IsNullOrEmpty(Price(id))){ done(PurchaseResult.Unavailable); return; }
            Busy=true;
            bool finished=false;
            void Complete(PurchaseResult status,Receipt receipt)
            {
                if(finished) return;
                finished=true;
                Busy=false;
                if(status==PurchaseResult.Granted){
                    try { status=receipt.Product==id ? Apply(receipt,inventory) : PurchaseResult.Failed; }
                    catch(Exception e){ UnityEngine.Debug.LogException(e); status=PurchaseResult.Failed; }
                }
                done(status);
            }
            try { adapter.Buy(id,Complete); }
            catch(Exception e) { UnityEngine.Debug.LogException(e); Complete(PurchaseResult.Failed,default); }
        }
    }
}
