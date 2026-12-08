using System;
using System.Collections.Generic;
using NeonSling.Core;
using NeonSling.Runtime.Config;
using NeonSling.Runtime.Feedback;
using NeonSling.Runtime.Services;
using NeonSling.Runtime.States;
using NeonSling.Runtime.UI;
using UnityEngine;

namespace NeonSling.Runtime.Gameplay
{
    public sealed class GameManager : MonoBehaviour
    {
        [Header("Config & References")]
        [SerializeField] private SlingBalanceSO _balance;
        [SerializeField] private CosmeticCatalogSO _cosmeticCatalog;
        [SerializeField] private BallController _ball;
        [SerializeField] private SlingLauncherController _launcher;
        [SerializeField] private StrikerController _striker;
        [SerializeField] private ParticleFeedback _particleFeedback;
        [SerializeField] private InfiniteGround _ground;
        [SerializeField] private WorldSpawner _spawner;
        [SerializeField] private InputReader _input;

        [Header("UI")]
        [SerializeField] private HudView _hud;
        [SerializeField] private PowerMeterView _powerMeter;
        [SerializeField] private UpgradePanelView _upgradePanel;
        [SerializeField] private ShopPanelView _shop;
        [SerializeField] private AdSimulationOverlay _adOverlay;

        [Header("Spawn")]
        [SerializeField] private Vector3 _startPosition = new Vector3(0f, -2.55f, 0f);

        private StateMachine _fsm;
        private AimingState _aimingState;
        private FlyingState _flyingState;
        private ResultUpgradeState _resultState;

        private SaveDataService _saveService;
        private PlayerWallet _wallet;
        private PlayerSaveData _saveData;
        private UpgradeService _upgradeService;
        private CosmeticShopService _cosmeticShop;
        private RunRewardTracker _runRewardTracker;
        private IAnalyticsService _analyticsService;
        private IAdsService _adsService;

        private Action<int> _onCoinPickedUp;
        private int _runCollectedCoins;
        private bool _lastRunWasNewBest;

        public SlingBalanceSO Balance => _balance;
        public CosmeticCatalogSO CosmeticCatalog => _cosmeticCatalog;
        public BallController Ball => _ball;
        public SlingLauncherController Launcher => _launcher;
        public StrikerController Striker => _striker;
        public InfiniteGround Ground => _ground;
        public WorldSpawner Spawner => _spawner;
        public InputReader Input => _input;
        public HudView Hud => _hud;
        public PowerMeterView PowerMeter => _powerMeter;
        public UpgradePanelView UpgradePanel => _upgradePanel;
        public Vector3 StartPosition => _startPosition;
        public PlayerSaveData SaveData => _saveData;
        public PlayerWallet Wallet => _wallet;
        public UpgradeService Upgrades => _upgradeService;
        public CosmeticShopService Cosmetics => _cosmeticShop;
        public RunRewardTracker RunRewards => _runRewardTracker;
        public IAnalyticsService Analytics => _analyticsService;
        public IAdsService Ads => _adsService;
        public float CurrentDistance { get; private set; }

        public void ConfigureServices(IAdsService adsService, IAnalyticsService analyticsService)
        {
            if (adsService != null)
            {
                _adsService = adsService;
            }

            if (analyticsService != null)
            {
                _analyticsService = analyticsService;
            }
        }

        private void Awake()
        {
            if (_balance == null)
            {
                _balance = Resources.Load<SlingBalanceSO>("SlingBalanceConfig");
            }

            if (_cosmeticCatalog == null)
            {
                _cosmeticCatalog = Resources.Load<CosmeticCatalogSO>("CosmeticCatalog");
            }

            if (_launcher == null)
            {
                _launcher = FindAnyObjectByType<SlingLauncherController>();
            }

            if (_particleFeedback == null)
            {
                _particleFeedback = FindAnyObjectByType<ParticleFeedback>();
            }

            _saveService = new SaveDataService();
            _saveData = _saveService.Load();
            _wallet = new PlayerWallet(_saveData.Coins);
            _wallet.OnCoinsChanged += HandleCoinsChanged;
            _onCoinPickedUp = HandleCoinPickedUp;

            InitializeUpgradeService();
            InitializeCosmeticShop();
            InitializeSdkServices();

            _runRewardTracker = new RunRewardTracker();
            _runRewardTracker.OnStateChanged += HandleRunRewardStateChanged;

            _fsm = new StateMachine();
            _aimingState = new AimingState(this);
            _flyingState = new FlyingState(this);
            _resultState = new ResultUpgradeState(this);

            if (_upgradePanel != null)
            {
                _upgradePanel.Bind(
                    type => TryPurchaseUpgrade(type),
                    PlayAgain,
                    () => TryClaimDoubleRunCoins(),
                    OpenShop);
            }

            if (_shop != null)
            {
                _shop.Bind(this);
            }

            if (_hud != null)
            {
                _hud.BindShopButton(OpenShop);
            }

            if (_adOverlay == null)
            {
                _adOverlay = FindAnyObjectByType<AdSimulationOverlay>(FindObjectsInactive.Include);
            }
            if (_adOverlay != null && _adsService is MockRewardedAdsService mockAds)
            {
                _adOverlay.Bind(mockAds);
            }
        }

        private void Start()
        {
            if (_balance == null)
            {
                Debug.LogError("[NeonSling] GameManager._balance is null! Ensure Resources/SlingBalanceConfig.asset exists.", this);
                enabled = false;
                return;
            }

            if (_hud != null)
            {
                _hud.SetBestDistance(_saveData.BestDistance);
                _hud.SetCoins(_wallet.Coins, instant: true);
            }
            ApplyEquippedSkins();
            _fsm.ChangeState(_aimingState);
        }

        private void Update()
        {
            _fsm.Tick(Time.deltaTime);
        }

        private void FixedUpdate()
        {
            _fsm.FixedTick(Time.fixedDeltaTime);
        }

        private void OnDestroy()
        {
            if (_wallet != null)
            {
                _wallet.OnCoinsChanged -= HandleCoinsChanged;
            }
            if (_runRewardTracker != null)
            {
                _runRewardTracker.OnStateChanged -= HandleRunRewardStateChanged;
            }
            GameEvents.ClearAll();
        }

        public void PrepareRun()
        {
            CurrentDistance = 0f;
            _runCollectedCoins = 0;
            _lastRunWasNewBest = false;
            _runRewardTracker?.ResetForNewRun();

            float bounciness = SlingCalculator.CalculateBounciness(
                GetUpgradeLevel(UpgradeType.Bounce),
                _balance.BaseBounciness,
                _balance.BouncinessPerLevel,
                _balance.MaxBounciness);

            float boostMultiplier = SlingCalculator.CalculateBoostMultiplier(
                GetUpgradeLevel(UpgradeType.BoostForce),
                _balance.BoostPerLevel);

            _ball.ConfigureBalance(_balance);
            _ball.ResetToStart(_startPosition, bounciness, boostMultiplier);
            if (_launcher != null)
            {
                _launcher.ResetLauncher(_startPosition, _balance != null ? _balance.LaunchAngleDegrees : 42f);
            }
            if (_striker != null)
            {
                if (_launcher != null && _striker.gameObject.activeSelf)
                {
                    _striker.gameObject.SetActive(false);
                }
                else
                {
                    _striker.ResetPose();
                }
            }
            _ground.ResetGround();
            _spawner.ResetWorld(_saveData.BestDistance, _onCoinPickedUp);

            if (_hud != null)
            {
                _hud.SetDistance(0f);
                _hud.SetBestDistance(_saveData.BestDistance);
                _hud.SetCoins(_wallet.Coins);
                _hud.ResetNewRecordBanner();
            }
        }

        public void NotifyNewRecordCrossed()
        {
            if (_hud != null)
            {
                _hud.TriggerNewRecordBanner();
            }
        }

        public void NotifyRunStarted()
        {
            string ballSkin = _cosmeticShop != null ? _cosmeticShop.EquippedBallSkinId : _saveData.EquippedBallSkinId;
            string launcherSkin = _cosmeticShop != null ? _cosmeticShop.EquippedLauncherSkinId : _saveData.EquippedLauncherSkinId;
            _analyticsService?.LogRunStarted(_saveData.TotalRuns + 1, ballSkin, launcherSkin);
        }

        public void UpdateRunDistance(float distance)
        {
            CurrentDistance = distance;
            if (_hud != null)
            {
                _hud.SetDistance(distance);
            }
        }

        public void TransitionToFlying() => _fsm.ChangeState(_flyingState);

        public void TransitionToResult() => _fsm.ChangeState(_resultState);

        public void CompleteRunAndSave(out int earnedCoins, out bool isNewBest)
        {
            earnedCoins = SlingCalculator.CalculateRunCoins(
                CurrentDistance,
                _runCollectedCoins,
                _balance.CoinsPerMeter,
                GetUpgradeLevel(UpgradeType.Income),
                _balance.IncomePerLevel);

            _runRewardTracker.RecordRunCompleted(earnedCoins, _wallet);

            isNewBest = CurrentDistance > _saveData.BestDistance;
            _lastRunWasNewBest = isNewBest;
            if (isNewBest)
            {
                _saveData.BestDistance = CurrentDistance;
                if (_hud != null)
                {
                    _hud.SetBestDistance(_saveData.BestDistance);
                }
            }

            _saveData.TotalRuns++;
            PersistSaveData();

            _analyticsService?.LogRunCompleted(_saveData.TotalRuns, CurrentDistance, earnedCoins, isNewBest);
        }

        public int GetUpgradeLevel(UpgradeType type)
        {
            return _upgradeService != null ? _upgradeService.GetLevel(type) : _saveData.GetUpgradeLevel(type);
        }

        public int GetUpgradeCost(UpgradeType type)
        {
            return _upgradeService != null ? _upgradeService.GetNextCost(type) : 0;
        }

        public bool TryPurchaseUpgrade(UpgradeType type)
        {
            if (_upgradeService == null) return false;

            if (!_upgradeService.TryPurchaseUpgrade(type, _wallet, out int newLevel, out int spentCost))
            {
                return false;
            }

            _saveData.SetUpgradeLevel(type, newLevel);
            PersistSaveData();
            RefreshUpgradeUI();
            GameEvents.RaiseUpgraded();
            _analyticsService?.LogUpgradePurchased(type, newLevel, spentCost, _wallet.Coins);
            return true;
        }

        public bool TryClaimDoubleRunCoins()
        {
            if (_runRewardTracker == null) return false;

            return _runRewardTracker.TryClaimDoubleCoins(
                _adsService,
                _wallet,
                _analyticsService,
                bonusCoins =>
                {
                    PersistSaveData();
                    RefreshResultSummaryUI(_lastRunWasNewBest);
                    RefreshUpgradeUI();
                    GameEvents.RaiseRunCoinsDoubled(bonusCoins);
                });
        }

        public bool TryUnlockSkinWithCoins(string skinId)
        {
            if (_cosmeticShop == null || !_cosmeticShop.TryGetDefinition(skinId, out CosmeticDefinition def))
            {
                return false;
            }

            if (!_cosmeticShop.TryUnlockWithCoins(skinId, _wallet))
            {
                return false;
            }

            SyncCosmeticsToSaveData();
            PersistSaveData();
            RefreshUpgradeUI();
            GameEvents.RaiseSkinUnlocked(def.Id);
            _analyticsService?.LogSkinUnlocked(def.Id, def.Category, UnlockMethod.Coins, def.CoinCost);
            return true;
        }

        public bool TryWatchAdForSkin(string skinId, Action<bool, bool> onCompleted = null)
        {
            if (_cosmeticShop == null ||
                _adsService == null ||
                !_adsService.IsRewardedAdReady ||
                !_cosmeticShop.CanWatchAdForSkin(skinId) ||
                !_cosmeticShop.TryGetDefinition(skinId, out CosmeticDefinition def))
            {
                onCompleted?.Invoke(false, false);
                return false;
            }

            string placement = $"skin_unlock_{def.Id}";
            _adsService.ShowRewardedAd(placement, rewarded =>
            {
                _analyticsService?.LogRewardedAdCompleted(placement, rewarded);
                if (!rewarded)
                {
                    onCompleted?.Invoke(false, false);
                    return;
                }

                bool recorded = _cosmeticShop.RecordRewardedAdWatch(
                    def.Id,
                    out bool unlockedNow,
                    out int _,
                    out int requiredAds);

                if (recorded)
                {
                    SyncCosmeticsToSaveData();
                    PersistSaveData();
                }

                if (unlockedNow)
                {
                    GameEvents.RaiseSkinUnlocked(def.Id);
                    _analyticsService?.LogSkinUnlocked(def.Id, def.Category, UnlockMethod.RewardedAd, requiredAds);
                }

                onCompleted?.Invoke(true, unlockedNow);
            });

            return true;
        }

        public bool TryEquipSkin(string skinId)
        {
            if (_cosmeticShop == null || !_cosmeticShop.TryEquip(skinId))
            {
                return false;
            }

            SyncCosmeticsToSaveData();
            PersistSaveData();
            ApplyEquippedSkins();
            GameEvents.RaiseSkinEquipped(skinId);
            return true;
        }

        public void OpenShop()
        {
            if (_shop != null) _shop.Show();
        }

        public void ApplyEquippedSkins()
        {
            if (_cosmeticCatalog == null || _cosmeticShop == null) return;

            if (_cosmeticCatalog.TryGetSkin(_cosmeticShop.EquippedBallSkinId, out CosmeticSkinSO ballSkin))
            {
                if (_ball != null)
                {
                    _ball.ApplySkin(ballSkin.PrimarySprite, ballSkin.PrimaryColor, ballSkin.TrailGradient);
                }
                if (_particleFeedback != null)
                {
                    _particleFeedback.SetBallParticleColor(ballSkin.ParticleColor);
                }
            }

            if (_cosmeticCatalog.TryGetSkin(_cosmeticShop.EquippedLauncherSkinId, out CosmeticSkinSO launcherSkin))
            {
                if (_launcher != null)
                {
                    _launcher.ApplySkin(launcherSkin);
                }
                else if (_striker != null)
                {
                    _striker.ApplyAccent(launcherSkin.AccentColor);
                }
            }
        }

        public void RefreshResultSummaryUI(bool isNewBest)
        {
            if (_upgradePanel == null) return;

            int totalEarned = _runRewardTracker != null ? _runRewardTracker.TotalEarnedCoins : 0;
            _upgradePanel.RefreshSummary(
                CurrentDistance,
                _saveData.BestDistance,
                totalEarned,
                isNewBest);
        }

        public void RefreshUpgradeUI()
        {
            if (_upgradePanel == null) return;

            _upgradePanel.RefreshUpgrades(_wallet.Coins, _upgradeService, _balance);

            if (_runRewardTracker != null)
            {
                _upgradePanel.RefreshDoubleCoinsButton(
                    _runRewardTracker.CanClaimDoubleCoins(_adsService),
                    _runRewardTracker.HasClaimedDoubleCoins,
                    _runRewardTracker.IsClaimInProgress,
                    _runRewardTracker.BaseEarnedCoins);
            }
        }

        private void InitializeUpgradeService()
        {
            List<UpgradeSpec> specs = _balance != null
                ? _balance.BuildUpgradeSpecs()
                : new List<UpgradeSpec>
                {
                    new UpgradeSpec(UpgradeType.Power, "POWER", 20, 1.55f),
                    new UpgradeSpec(UpgradeType.Bounce, "BOUNCE", 20, 1.55f),
                    new UpgradeSpec(UpgradeType.BoostForce, "BOOST", 25, 1.55f),
                    new UpgradeSpec(UpgradeType.Income, "INCOME", 25, 1.55f)
                };

            _upgradeService = new UpgradeService(specs);
            IReadOnlyList<UpgradeType> registered = _upgradeService.RegisteredTypes;
            for (int i = 0; i < registered.Count; i++)
            {
                UpgradeType type = registered[i];
                _upgradeService.SetLevel(type, _saveData.GetUpgradeLevel(type));
            }
        }

        private void InitializeCosmeticShop()
        {
            List<CosmeticDefinition> definitions = _cosmeticCatalog != null
                ? _cosmeticCatalog.BuildCoreDefinitions()
                : CosmeticCatalogSO.BuildFallbackCatalog();

            var adProgress = new List<CosmeticAdProgress>();
            if (_saveData.SkinAdProgress != null)
            {
                for (int i = 0; i < _saveData.SkinAdProgress.Count; i++)
                {
                    SkinAdProgressEntry entry = _saveData.SkinAdProgress[i];
                    adProgress.Add(new CosmeticAdProgress(entry.SkinId, entry.WatchedAds));
                }
            }

            _cosmeticShop = new CosmeticShopService(
                definitions,
                _saveData.UnlockedSkinIds,
                adProgress,
                _saveData.EquippedBallSkinId,
                _saveData.EquippedLauncherSkinId);

            SyncCosmeticsToSaveData();
        }

        private void InitializeSdkServices()
        {
            if (_analyticsService == null)
            {
                _analyticsService = new MockAnalyticsService();
            }

            if (_adsService == null)
            {
                if (!TryGetComponent(out MockRewardedAdsService existingAds))
                {
                    existingAds = gameObject.AddComponent<MockRewardedAdsService>();
                }
                _adsService = existingAds;
            }
        }

        private void SyncCosmeticsToSaveData()
        {
            if (_cosmeticShop == null) return;

            _saveData.UnlockedSkinIds = _cosmeticShop.ExportUnlockedSkinIds();
            _saveData.EquippedBallSkinId = _cosmeticShop.EquippedBallSkinId;
            _saveData.EquippedLauncherSkinId = _cosmeticShop.EquippedLauncherSkinId;

            List<CosmeticAdProgress> exportedProgress = _cosmeticShop.ExportAdProgress();
            if (_saveData.SkinAdProgress == null)
            {
                _saveData.SkinAdProgress = new List<SkinAdProgressEntry>(exportedProgress.Count);
            }
            else
            {
                _saveData.SkinAdProgress.Clear();
            }

            for (int i = 0; i < exportedProgress.Count; i++)
            {
                CosmeticAdProgress item = exportedProgress[i];
                _saveData.SkinAdProgress.Add(new SkinAdProgressEntry(item.SkinId, item.WatchedAds));
            }
        }

        private void PersistSaveData()
        {
            _saveData.Coins = _wallet.Coins;
            _saveService.Save(_saveData);
        }

        private void HandleRunRewardStateChanged()
        {
            RefreshUpgradeUI();
        }

        private void HandleCoinPickedUp(int value)
        {
            _runCollectedCoins += value;
        }

        private void HandleCoinsChanged(int newTotal)
        {
            if (_hud != null)
            {
                _hud.SetCoins(newTotal);
            }
        }

        private void PlayAgain()
        {
            if (_shop != null) _shop.Hide();
            _fsm.ChangeState(_aimingState);
        }
    }
}
