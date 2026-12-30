using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using VContainer;
using VContainer.Unity;

namespace TrashEmpire
{
    [RequireComponent(typeof(CityShift))]
    public sealed class CityLifetimeScope : LifetimeScope
    {
        readonly UnityLifecycle lifecycle = new UnityLifecycle();

        void OnApplicationQuit() => lifecycle.Quit();

#if UNITY_ANDROID && !UNITY_EDITOR
        // Opening the Android keyboard can change focus without suspending the game.
        void OnApplicationPause(bool paused) => lifecycle.SetActive(!paused);
#else
        void OnApplicationFocus(bool focused) => lifecycle.SetActive(focused);
#endif

        [SerializeField] Camera gameplayCamera;

        public void BindCamera(Camera sceneCamera)
        {
            gameplayCamera = sceneCamera;
        }

        static void RegisterPlatform(IContainerBuilder builder,StorePlan plan)
        {
#if RUSTORE && (!UNITY_ANDROID || YANDEX || ITCH || PAY_YANDEX || PAY_ITCH || ADS_YANDEX || ADS_ITCH)
#error RUSTORE requires Android and native providers
#endif
#if PAY_RUSTORE && (!RUSTORE || PAY_NONE)
#error PAY_RUSTORE requires RUSTORE and excludes PAY_NONE
#endif
#if ADS_YANDEX_MOBILE && (!UNITY_ANDROID || ADS_NONE || ADS_TEST || ADS_YANDEX || ADS_ITCH)
#error Select Android and only one ad provider
#endif
#if (YANDEX && ITCH) || (PAY_YANDEX && PAY_ITCH) || (PAY_NONE && (PAY_YANDEX || PAY_ITCH))
#error Select only one store and one payment provider
#endif
#if (ADS_YANDEX && ADS_ITCH) || (ADS_NONE && (ADS_YANDEX || ADS_ITCH || ADS_TEST)) || (ADS_TEST && (ADS_YANDEX || ADS_ITCH))
#error Select only one ADS provider
#endif
#if UNITY_WEBGL && !UNITY_EDITOR && (YANDEX || PAY_YANDEX || ADS_YANDEX)
#if PAY_YANDEX || (YANDEX && !PAY_NONE && !PAY_ITCH)
            var sdk=YandexSdk.Start(true);
            builder.RegisterInstance<IPaymentAdapter>(new YandexPayments(sdk,plan));
#else
            var sdk=YandexSdk.Start(false);
            builder.RegisterInstance<IPaymentAdapter>(new DisabledPayments());
#endif
            builder.RegisterInstance<IGamePlatform>(sdk);
#else
            builder.RegisterInstance<IGamePlatform>(new LocalPlatform());
#if UNITY_ANDROID && !UNITY_EDITOR && RUSTORE && PAY_RUSTORE
            builder.RegisterInstance<IPaymentAdapter>(new RuStorePayments(plan));
#elif UNITY_WEBGL && (PAY_ITCH || (ITCH && !PAY_NONE))
            builder.RegisterInstance<IPaymentAdapter>(new ItchPayments());
#elif UNITY_EDITOR && !PAY_NONE
            builder.RegisterInstance<IPaymentAdapter>(new EditorPayments());
#else
            builder.RegisterInstance<IPaymentAdapter>(new DisabledPayments());
#endif
#endif
#if UNITY_WEBGL && !UNITY_EDITOR && ADS_YANDEX
            builder.RegisterInstance<IAdAdapter>(new YandexAds(sdk));
#elif UNITY_ANDROID && !UNITY_EDITOR && ADS_YANDEX_MOBILE
            builder.Register<MobileAdsAdapter>(Lifetime.Singleton).As<IAdAdapter>();
#elif UNITY_EDITOR && ADS_TEST
            builder.RegisterInstance<IAdAdapter>(new EditorAds());
#else
            builder.RegisterInstance<IAdAdapter>(new DisabledAds("None"));
#endif
        }

        protected override void Configure(IContainerBuilder builder)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            Application.targetFrameRate = 60;
#if DEVELOPMENT_BUILD || TRASH_FRAME_STATS
            gameObject.AddComponent<FrameStats>();
#endif
#endif
            var scene = GetComponent<CityShift>();
            var config = scene.config;
            ContactShadows.Setup(scene, gameplayCamera);
            builder.RegisterInstance(scene);
            builder.RegisterInstance(config);
            builder.RegisterInstance(config.audio);
            builder.Register<GameAudio>(Lifetime.Singleton).As<IGameAudio>();
            builder.Register<WorldAudio>(Lifetime.Singleton);
            builder.Register<ShiftAudio>(Lifetime.Singleton);
            builder.RegisterInstance(config.district);
            builder.RegisterInstance(config.park);
            builder.RegisterInstance(config.playground);
            builder.RegisterInstance(config.factory);
            builder.RegisterInstance(config.delivery);
            builder.Register<SalvageSession>(Lifetime.Singleton);
            builder.Register<AirportView>(Lifetime.Singleton);
            builder.Register<AirportOpening>(Lifetime.Singleton);
            builder.Register<SalvageAnimation>(Lifetime.Singleton);
            builder.Register<DeliverySession>(Lifetime.Singleton);
            builder.Register<FactorySession>(Lifetime.Singleton);
            builder.Register<MarketSession>(Lifetime.Singleton);
            builder.Register<ProjectOpening>(Lifetime.Singleton);
            builder.Register<ProjectView>(Lifetime.Singleton);
            builder.Register<Playground>(Lifetime.Singleton);
            builder.Register<ParkSession>(Lifetime.Singleton);
            builder.Register<DistrictView>(Lifetime.Singleton);
            var prefs = new PlayerPrefsStorage();
#if UNITY_WEBGL && !UNITY_EDITOR
            ISaveStorage storage = new WebGLSaveStorage("/idbfs", prefs);
#elif UNITY_ANDROID && !UNITY_EDITOR
            ISaveStorage storage = new AndroidSaveStorage(Application.persistentDataPath, prefs);
#else
            ISaveStorage storage = prefs;
#endif
            builder.RegisterInstance<ISaveStorage>(storage);
            builder.RegisterInstance<IApplicationLifecycle>(lifecycle);
#if UNITY_ANDROID && !UNITY_EDITOR
            builder.Register<ITimeProvider, AndroidTimeProvider>(Lifetime.Singleton);
#else
            builder.Register<ITimeProvider, SystemTimeProvider>(Lifetime.Singleton);
#endif
            builder.Register<PedestrianSystem>(Lifetime.Singleton);
            builder.Register<CityUpkeep>(Lifetime.Singleton);
            RegisterPlatform(builder,config.store);
            builder.Register<AdService>(Lifetime.Singleton);
            builder.Register<InterstitialPolicy>(Lifetime.Singleton);
            builder.Register<StoreService>(Lifetime.Singleton);
            builder.Register<Payments>(Lifetime.Singleton);
            builder.Register<ShiftSave>(Lifetime.Singleton);
            builder.RegisterInstance(gameplayCamera);
            builder.Register(_ =>
            {
                var go = new GameObject("City input", typeof(EventSystem), typeof(InputSystemUIInputModule));
                go.transform.SetParent(transform, false);
                return go.GetComponent<EventSystem>();
            }, Lifetime.Singleton);

            builder.Register<ShiftInput>(Lifetime.Singleton).As<IShiftInput>();
            builder.RegisterInstance(scene.line.GetComponent<ConveyorView>());
            builder.RegisterInstance(config.crusherRecipe);
            builder.Register<ProductionLine>(Lifetime.Singleton);
            builder.Register(r => new ShiftModel(scene.plastic.Length, config, r.Resolve<ProductionLine>()), Lifetime.Singleton);
            builder.Register(r => new BottleField(scene.plastic, scene.supplies, scene.bottlePrefab, scene.transform, config, r.Resolve<CityUpkeep>()), Lifetime.Singleton);
            builder.Register<PlayerDriver>(Lifetime.Singleton);
            builder.Register(_ => new CollectorView(scene.worker, scene.bottlePrefab, config.backpackCapacity, config, config.crusherRecipe.product),
                Lifetime.Singleton);
            builder.Register(resolver =>
            {
                var partner = new CollectorView(scene.helper, scene.bottlePrefab, config.assistantCapacity, config);
                return new AssistantDriver(scene.helper, partner, resolver.Resolve<BottleField>(),
                    resolver.Resolve<ShiftModel>(), scene.sale, scene.marketSale, resolver.Resolve<Playground>(), scene.crusher);
            }, Lifetime.Singleton);

            builder.Register<GameText>(Lifetime.Singleton);
            builder.Register<HudFactory>(Lifetime.Singleton);
            builder.Register<ShiftFeedback>(Lifetime.Singleton);
            builder.Register<ShiftFinale>(Lifetime.Singleton);
            builder.Register<CityNavigation>(Lifetime.Singleton);
            builder.Register<ShiftHud>(Lifetime.Singleton);
            builder.RegisterEntryPoint<ShiftLoop>();
        }
    }
}
