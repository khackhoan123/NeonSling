using NeonSling.Core;
using NeonSling.Runtime.Config;
using NeonSling.Runtime.Feedback;
using NeonSling.Runtime.States;
using NeonSling.Runtime.UI;
using UnityEngine;

namespace NeonSling.Runtime.Gameplay
{
    public sealed class GameManager : MonoBehaviour
    {
        [Header("Config & References")]
        [SerializeField] private SlingBalanceSO _balance;
        [SerializeField] private BallController _ball;
        [SerializeField] private StrikerController _striker;
        [SerializeField] private InfiniteGround _ground;
        [SerializeField] private WorldSpawner _spawner;
        [SerializeField] private InputReader _input;

        [Header("UI")]
        [SerializeField] private HudView _hud;
        [SerializeField] private PowerMeterView _powerMeter;
        [SerializeField] private UpgradePanelView _upgradePanel;

        [Header("Spawn")]
        [SerializeField] private Vector3 _startPosition = new Vector3(0f, -2.55f, 0f);

        private StateMachine _fsm;
        private AimingState _aimingState;
        private FlyingState _flyingState;
        private ResultUpgradeState _resultState;

        private SaveDataService _saveService;
        private PlayerWallet _wallet;
        private PlayerSaveData _saveData;
        private System.Action<int> _onCoinPickedUp;
        private int _runCollectedCoins;

        public SlingBalanceSO Balance => _balance;
        public BallController Ball => _ball;
        public StrikerController Striker => _striker;
        public InfiniteGround Ground => _ground;
        public WorldSpawner Spawner => _spawner;
        public InputReader Input => _input;
        public PowerMeterView PowerMeter => _powerMeter;
        public UpgradePanelView UpgradePanel => _upgradePanel;
        public Vector3 StartPosition => _startPosition;
        public PlayerSaveData SaveData => _saveData;
        public float CurrentDistance { get; private set; }

        private void Awake()
        {
            if (_balance == null)
            {
                _balance = Resources.Load<SlingBalanceSO>("SlingBalanceConfig");
            }

            _saveService = new SaveDataService();
            _saveData = _saveService.Load();
            _wallet = new PlayerWallet(_saveData.Coins);
            _wallet.OnCoinsChanged += HandleCoinsChanged;
            _onCoinPickedUp = HandleCoinPickedUp;

            _fsm = new StateMachine();
            _aimingState = new AimingState(this);
            _flyingState = new FlyingState(this);
            _resultState = new ResultUpgradeState(this);

            if (_upgradePanel != null)
            {
                _upgradePanel.Bind(
                    TryUpgradePower,
                    TryUpgradeBounce,
                    TryUpgradeIncome,
                    PlayAgain);
            }
        }

        private void Start()
        {
            if (_balance == null)
            {
                Debug.LogError("[NeonSling] GameManager._balance is null! Run Tools -> NeonSling -> Build Complete Scene.", this);
                enabled = false;
                return;
            }

            if (_hud != null)
            {
                _hud.SetBestDistance(_saveData.BestDistance);
                _hud.SetCoins(_wallet.Coins);
            }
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
            GameEvents.ClearAll();
        }

        public void PrepareRun()
        {
            CurrentDistance = 0f;
            _runCollectedCoins = 0;

            float bounciness = SlingCalculator.CalculateBounciness(
                _saveData.BounceLevel,
                _balance.BaseBounciness,
                _balance.BouncinessPerLevel,
                _balance.MaxBounciness);

            _ball.ConfigureBalance(_balance);
            _ball.ResetToStart(_startPosition, bounciness);
            if (_striker != null) _striker.ResetPose();
            _ground.ResetGround();
            _spawner.ResetWorld(_saveData.BestDistance, _onCoinPickedUp);

            if (_hud != null)
            {
                _hud.SetDistance(0f);
                _hud.SetBestDistance(_saveData.BestDistance);
                _hud.SetCoins(_wallet.Coins);
            }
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
                _saveData.IncomeLevel,
                _balance.IncomePerLevel);

            _wallet.AddCoins(earnedCoins);

            isNewBest = CurrentDistance > _saveData.BestDistance;
            if (isNewBest)
            {
                _saveData.BestDistance = CurrentDistance;
                if (_hud != null)
                {
                    _hud.SetBestDistance(_saveData.BestDistance);
                }
            }

            _saveData.TotalRuns++;
            _saveData.Coins = _wallet.Coins;
            _saveService.Save(_saveData);
        }

        public void RefreshUpgradeUI()
        {
            if (_upgradePanel == null) return;

            int powerCost = SlingCalculator.CalculateUpgradeCost(_saveData.PowerLevel, _balance.PowerBaseCost, _balance.UpgradeCostGrowth);
            int bounceCost = SlingCalculator.CalculateUpgradeCost(_saveData.BounceLevel, _balance.BounceBaseCost, _balance.UpgradeCostGrowth);
            int incomeCost = SlingCalculator.CalculateUpgradeCost(_saveData.IncomeLevel, _balance.IncomeBaseCost, _balance.UpgradeCostGrowth);

            _upgradePanel.RefreshUpgradeButtons(
                _wallet.Coins,
                _saveData.PowerLevel, powerCost,
                _saveData.BounceLevel, bounceCost,
                _saveData.IncomeLevel, incomeCost);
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

        private void TryUpgradePower()
        {
            int cost = SlingCalculator.CalculateUpgradeCost(_saveData.PowerLevel, _balance.PowerBaseCost, _balance.UpgradeCostGrowth);
            if (!_wallet.TrySpend(cost)) return;

            _saveData.PowerLevel++;
            PersistUpgrade();
        }

        private void TryUpgradeBounce()
        {
            int cost = SlingCalculator.CalculateUpgradeCost(_saveData.BounceLevel, _balance.BounceBaseCost, _balance.UpgradeCostGrowth);
            if (!_wallet.TrySpend(cost)) return;

            _saveData.BounceLevel++;
            PersistUpgrade();
        }

        private void TryUpgradeIncome()
        {
            int cost = SlingCalculator.CalculateUpgradeCost(_saveData.IncomeLevel, _balance.IncomeBaseCost, _balance.UpgradeCostGrowth);
            if (!_wallet.TrySpend(cost)) return;

            _saveData.IncomeLevel++;
            PersistUpgrade();
        }

        private void PersistUpgrade()
        {
            _saveData.Coins = _wallet.Coins;
            _saveService.Save(_saveData);
            RefreshUpgradeUI();
            GameEvents.RaiseUpgraded();
        }

        private void PlayAgain()
        {
            _fsm.ChangeState(_aimingState);
        }
    }
}
