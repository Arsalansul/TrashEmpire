using UnityEngine;
using UnityEngine.Localization.Tables;

namespace TrashEmpire
{
    [CreateAssetMenu(menuName = "Trash Empire/Shift config")]
    public sealed class ShiftConfig : ScriptableObject
    {
        public TradePlan trade = new();
        public CrowdPlan crowd = new();
        [Min(1)] public float recipeRange = 8, recipeHeight = 5.3f;
        public IndustryPlan industry = new();
        public SalvagePlan salvage = new();
        public ProjectPlan projects = new();
        public bool trackEconomy=true, logEconomy;
        [Min(1)] public int journalSize=128;
        public DevelopmentPlan development=new();
        public AdPlan ads=new();
        public StorePlan store=new();
        public RewardPlan rewards=new();
        public ResidentPlan residents = new();
        public FeedbackPlan feedback = new();
        public FinalePlan finale = new();
        [System.Serializable]
        public sealed class EquipmentTier
        {
            [Min(1)] public int cost, slots, helperSlots;
            [Min(.01f)] public float radius, speed, interval;
        }
        public EquipmentTier[] equipment = new EquipmentTier[0];

        [Min(1)] public int assistantCapacity = 5;
        public AudioPlan audio = new();

        [Header("Localization")]
        public StringTable russian, english;

        [Header("Container deliveries")]
        [Min(.01f)] public float refillSeconds = 20;
        [Min(1)] public int bottlesPerBin = 10;
        [Min(1)] public int columns = 5;
        [Min(1)] public int rows = 2;
        public Vector3 bottleSpacing = new(.34f, .66f, .42f);

        [Header("Economy")]
        [Min(1)] public int startingCapacity = 5;
        [Min(1)] public int backpackCapacity = 10;
        [Min(1)] public int salePrice = 5;
        public ProductionRecipe crusherRecipe;
        [Min(0)] public int backpackCost = 25;
        [Min(0)] public int crusherCost = 100;
        [Min(0)] public int assistantCost = 200;
        [Min(0)] public int conveyorCost = 300;
        public DistrictPlan district;
        public ParkPlan park;
        public PlaygroundPlan playground;
        public FactoryPlan factory;
        public DeliveryPlan delivery;
        [Min(0)] public int parkCost = 500;

        [Header("Interactions")]
        [Min(.01f)] public float pickupInterval = .11f;
        [Min(.01f)] public float saleInterval = .08f;
        [Min(.01f)] public float pickupRadius = 1.65f;
        [Min(.01f)] public float saleRadius = 1.12f;
        [Min(.01f)] public float crusherRadius = 1.25f;
        [Min(.01f)] public float gateRadius = 1.6f;
        [Min(.01f)] public float stackSpacing = .34f;
        [Min(.01f)] public float stackWidth = .82f;

        [Header("Movement and input")]
        [Min(.01f)] public float moveSpeed = 6;
        [Min(.01f)] public float assistantSpeed = 4;
        [Min(0)] public float assistantSearchRadius = 5;
        [Min(.01f)] public float arrivalRadius = .3f;
        [Min(1)] public float joystickRadius = 54;
        [Min(1)] public float stickSnap = 1.7f;
        public float startYaw = 145;

        [Header("Camera")]
        [Min(1)] public float zoom = 10.4f;
        [Min(1)] public float introZoom = 14.25f;
        [Min(.01f)] public float zoomSpeed = 4;
        [Min(1)] public float cameraDistance = 34;
        [Range(0,1)] public float horizontalFollow = .71f;
        public float introStart = -10;
        [Min(.01f)] public float introDistance = 6;
        public float focusHeight = 1;
        public float focusAhead = 1;
        public float focusLimit = -2;

        [Header("District limits and waypoints")]
        public float halfWidth = 20;
        public float south = -17;
        public float north = 60;
        public float passageStart = 16;
        public float passageEnd = 27;
        public float passageHalfWidth = 1.8f;
        [Min(.1f)] public float marketSaleRadius = 1.45f;
        public float marketZoom = 13.5f, marketLookAhead = 4f;
        public float marketTarget = 32;
        public float groundHeight = .09f;
        public float directRouteLimit = -8;
        public Vector2 firstTurn = new(3,-12.5f);
        public Vector2 secondTurn = new(11.9f,-7);
        public float lastTurn = 7;

        [Header("HUD guidance")]
        public float stickTravel = 37;
        public float arrowThreshold = 90;
        [Min(1)] public float pickupLessonSeconds = 5;
        public float bagOffset = 93;
        public int visibleStackBase = 3;
        public float bagRisePerItem = 6;

        [Header("Character motion")]
        public MotionSettings motion = new();

        [System.Serializable]
        public sealed class MotionSettings
        {
            public GameObject repairHammer;
            [Min(.1f)] public float repairHitsPerSecond = 1.65f;
            public Vector2 hammerAngles = new(-128,-26);
            public Vector2 repairLean = new(14,31);
            [Min(0)] public float repairDip = .095f;
            [Min(.01f)] public float pickupDuration = .24f;
            [Min(.01f)] public float fullStrideSpeed = 3;
            public float gaitResponse = 9;
            public float weightResponse = 4;
            public float strideFrequency = 2.85f;
            public float breathFrequency = 3.2f;
            public float reachResponse = 20;
            public Vector3 pitch = new(5, 6, 13);
            public float sway = .026f;
            public float loadSway = 6, loadBounce = 2;
            public float bounce = .065f;
            public float breathing = .016f;
            public float bend = .045f;
            public float legSwing = 39;
            public float armSwing = 34;
            public float footLift = .135f;
        }

        void OnValidate()
        {
            backpackCapacity = Mathf.Max(startingCapacity, backpackCapacity);
        }
    }
}
