using System.Collections.Generic;
using NUnit.Framework;

namespace TrashEmpire.Tests
{
    public class YandexSdkTests
    {
        readonly Queue<string> queue=new();
        readonly List<string> calls=new();
        YandexSdk sdk;
        int request;

        [SetUp]
        public void SetUp()
        {
            queue.Clear();
            calls.Clear();
            sdk=new YandexSdk(true,(command,value,id)=>{ calls.Add(command+" "+value); request=id; },
                ()=>queue.Count==0 ? null : queue.Dequeue());
        }

        void Receive(string json)
        {
            queue.Enqueue(json);
            sdk.Poll();
        }

        [Test]
        public void AdsRequireSessionAndIgnoreDuplicateAndStaleResults()
        {
            var ads=new YandexAds(sdk);
            Assert.False(ads.Ready(AdFormat.Rewarded,"daily"));
            Receive("{\"type\":\"initialized\"}");
            Assert.AreEqual("ready ",calls[0]);
            Assert.False(ads.SupportsInterstitials);
            Receive("{\"type\":\"catalog\"}");
            Assert.True(ads.SupportsInterstitials);
            Receive("{\"type\":\"pause\"}");
            Assert.False(ads.Ready(AdFormat.Rewarded,"daily"));
            Receive("{\"type\":\"resume\"}");
            var outcomes=new List<AdResult>();
            ads.Show(AdFormat.Rewarded,"daily",outcomes.Add);
            Assert.AreEqual("video daily",calls[1]);
            var success="{\"type\":\"ad\",\"request\":"+request+",\"result\":\"rewarded\"}";
            Receive(success);
            Receive(success);
            ads.Show(AdFormat.Interstitial,"shop",outcomes.Add);
            Receive(success);
            Receive("{\"type\":\"ad\",\"request\":"+request+",\"result\":\"unavailable\"}");
            CollectionAssert.AreEqual(new[]{AdResult.Rewarded,AdResult.Unavailable},outcomes);
        }

        [Test]
        public void OnlyCurrencyIsConsumedAndPricesComeFromSdk()
        {
            var plan=new StorePlan();
            var adapter=new YandexPayments(sdk,plan);
            var owned=new List<Receipt>();
            adapter.Recover(owned.Add);
            Receive("{\"type\":\"initialized\"}");
            Receive("{\"type\":\"owned\",\"product\":\"remove_interstitials\",\"token\":\"perm\"}");
            Receive("{\"type\":\"owned\",\"product\":\"starter\",\"token\":\"bundle\"}");
            Assert.AreEqual(2,owned.Count);
            foreach(var r in owned) adapter.Acknowledge(r);
            Assert.AreEqual(1,calls.Count);
            Receive("{\"type\":\"price\",\"product\":\"coins_small\",\"price\":\"20 YAN\"}");
            Assert.IsNull(adapter.Price(plan.purseId));
            Receive("{\"type\":\"catalog\"}");
            Assert.AreEqual("20 YAN",adapter.Price(plan.purseId));
            Assert.IsNull(adapter.Price(plan.safeId));
            int grants=0;
            adapter.Buy(plan.purseId,(status,receipt)=>{
                Assert.AreEqual(PurchaseResult.Granted,status);
                Assert.AreEqual(plan.purseId,receipt.Product);
                grants++;
                adapter.Acknowledge(receipt);
            });
            string result="{\"type\":\"bought\",\"request\":"+request+",\"product\":\"coins_small\",\"token\":\"paid\"}";
            Receive(result);
            Receive(result);
            Assert.AreEqual(1,grants);
            CollectionAssert.AreEqual(new[]{"ready ","buy coins_small","consume paid"},calls);
        }

        [Test]
        public void MissingOwnershipCheckDisablesForcedAdsButAllowsRewarded()
        {
            var ads=new YandexAds(sdk);
            Receive("{\"type\":\"initialized\"}");
            Receive("{\"type\":\"unavailable\"}");
            Assert.False(ads.Ready(AdFormat.Interstitial,"shop"));
            Assert.True(ads.Ready(AdFormat.Rewarded,"daily"));
        }
    }
}
