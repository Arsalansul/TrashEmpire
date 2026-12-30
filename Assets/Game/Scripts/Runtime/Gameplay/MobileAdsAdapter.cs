#if UNITY_ANDROID && !UNITY_EDITOR && ADS_YANDEX_MOBILE
using System;
using UnityEngine;
using YandexMobileAds;
using YandexMobileAds.Base;

namespace TrashEmpire
{
    internal sealed class MobileAdsAdapter : IAdAdapter, IDisposable
    {
        [Serializable] sealed class Units { public string rewarded = "", interstitial = ""; }
        readonly Units units;
        readonly RewardedAdLoader videos = new();
        readonly InterstitialAdLoader breaks = new();
        RewardedAd video;
        Interstitial ad;
        bool disposed, showing, loadingVideo, loadingAd;
        double retryVideo, retryAd;
        Action destroy;
        public string Provider => "yandex-mobile";
        public bool SupportsInterstitials => !string.IsNullOrWhiteSpace(units.interstitial);

        public MobileAdsAdapter()
        {
            var file = Resources.Load<TextAsset>("MobileAdUnits");
            units = file ? JsonUtility.FromJson<Units>(file.text) : new Units();
            YandexMobileAds.YandexAds.SetLocationTracking(false);
            Preload();
        }

        void Preload()
        {
            if (disposed || showing) return;
            double now = Time.realtimeSinceStartupAsDouble;
            if (video == null && !loadingVideo && now >= retryVideo && !string.IsNullOrWhiteSpace(units.rewarded)) {
                loadingVideo = true;
                videos.LoadAd(new AdRequest(units.rewarded),
                    value => { loadingVideo = false; if (disposed) value.Destroy(); else video = value; },
                    _ => { loadingVideo = false; retryVideo = Time.realtimeSinceStartupAsDouble + 30; });
            }
            if (ad == null && !loadingAd && now >= retryAd && SupportsInterstitials) {
                loadingAd = true;
                breaks.LoadAd(new AdRequest(units.interstitial),
                    value => { loadingAd = false; if (disposed) value.Destroy(); else ad = value; },
                    _ => { loadingAd = false; retryAd = Time.realtimeSinceStartupAsDouble + 30; });
            }
        }

        public bool Ready(AdFormat format, string placement)
        {
            Preload();
            return !disposed && !showing && (format == AdFormat.Rewarded ? video != null : ad != null);
        }

        public void Show(AdFormat format, string placement, Action<AdResult> finished)
        {
            if (!Ready(format, placement)) { finished(AdResult.Unavailable); return; }
            showing = true;
            bool rewarded = false, ended = false;
            void End(AdResult result) {
                if (ended || disposed) return;
                ended = true;
                showing = false;
                destroy?.Invoke();
                destroy = null;
                finished(result);
                Preload();
            }
            try {
                if (format == AdFormat.Rewarded) {
                    var current = video;
                    video = null;
                    destroy = current.Destroy;
                    current.OnRewarded += (_, _) => rewarded = true;
                    current.OnAdDismissed += (_, _) => End(rewarded ? AdResult.Rewarded : AdResult.Closed);
                    current.OnAdFailedToShow += (_, _) => End(AdResult.Failed);
                    current.Show();
                } else {
                    var current = ad;
                    ad = null;
                    destroy = current.Destroy;
                    current.OnAdDismissed += (_, _) => End(AdResult.Closed);
                    current.OnAdFailedToShow += (_, _) => End(AdResult.Failed);
                    current.Show();
                }
            } catch (Exception e) { Debug.LogException(e); End(AdResult.Failed); }
        }

        public void Dispose()
        {
            disposed = true;
            videos.CancelLoading();
            breaks.CancelLoading();
            video?.Destroy();
            ad?.Destroy();
            destroy?.Invoke();
        }
    }
}
#endif
