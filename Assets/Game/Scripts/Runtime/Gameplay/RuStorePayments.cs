#if UNITY_ANDROID && !UNITY_EDITOR && RUSTORE && PAY_RUSTORE
using System;
using System.Collections.Generic;
using RuStore.PayClient;
using UnityEngine;

namespace TrashEmpire
{
    internal sealed class RuStorePayments : IPaymentAdapter
    {
        readonly StorePlan plan;
        readonly Dictionary<string,string> prices = new();
        RuStorePayClient client => RuStorePayClient.Instance;
        public string Provider => "rustore";
        public bool LoadingCatalog { get; private set; }
        public string Price(string id) => prices.TryGetValue(id, out var price) ? price : null;

        public RuStorePayments(StorePlan plan) => this.plan = plan;

        bool Coins(string id) => id == plan.purseId || id == plan.safeId;
        bool Known(string id) => Coins(id) || id == plan.starterId || id == plan.removeAdsId;

        public void Recover(Action<Receipt> outstanding)
        {
            try { Load(outstanding); }
            catch (Exception e) { LoadingCatalog = false; Debug.LogException(e); }
        }

        void Load(Action<Receipt> outstanding)
        {
            LoadingCatalog = true;
            var ids = new[] { plan.purseId, plan.safeId, plan.starterId, plan.removeAdsId };
            client.GetProducts(Array.ConvertAll(ids, id => new ProductId(id)),
                error => { LoadingCatalog = false; Debug.LogWarning("RuStore catalog unavailable"); },
                products => {
                    LoadingCatalog = false;
                    prices.Clear();
                    foreach (var product in products) {
                        string id = product.productId.value;
                        var expected = Coins(id) ? ProductType.CONSUMABLE_PRODUCT : ProductType.NON_CONSUMABLE_PRODUCT;
                        if (Known(id) && product.type == expected)
                            prices[id] = product.amountLabel.value;
                    }
                });
            client.GetPurchases(error => Debug.LogWarning("RuStore recovery unavailable"),
                purchases => {
                    foreach (var item in purchases)
                        if (item is ProductPurchase p && Eligible(p))
                            outstanding(new Receipt(p.productId.value, p.purchaseId.value));
                });
        }

        bool Eligible(ProductPurchase p) =>
            p.status == ProductPurchaseStatus.CONFIRMED && Known(p.productId.value)
            && (!p.sandbox || Debug.isDebugBuild)
            && (!Coins(p.productId.value) || p.acknowledgementState == AcknowledgementState.PENDING);

        public void Buy(string product, Action<PurchaseResult,Receipt> complete)
        {
            void Failed() => complete(PurchaseResult.Failed, default);
            client.Purchase(new ProductPurchaseParams(new ProductId(product), quantity: new Quantity(1)),
                PreferredPurchaseType.ONE_STEP,
                error => complete(error is RuStorePaymentException.ProductPurchaseCancelled
                    ? PurchaseResult.Cancelled : PurchaseResult.Failed, default),
                result => client.GetPurchase(result.purchaseId, error => Failed(), item => {
                    if (item is ProductPurchase p && Eligible(p) && p.productId.value == product
                        && p.purchaseId.value == result.purchaseId.value)
                        complete(PurchaseResult.Granted, new Receipt(product, p.purchaseId.value));
                    else Failed();
                }));
        }

        public void Acknowledge(Receipt receipt)
        {
            client.UpdateAcknowledgementState(new PurchaseId(receipt.Token),
                AcknowledgementState.ACKNOWLEDGED, null,
                error => Debug.LogWarning("RuStore acknowledgement deferred"), _ => {});
        }
    }
}
#endif
