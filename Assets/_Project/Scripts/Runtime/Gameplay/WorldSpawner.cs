using System;
using System.Collections.Generic;
using NeonSling.Core;
using NeonSling.Runtime.Config;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;

namespace NeonSling.Runtime.Gameplay
{
    public sealed class WorldSpawner : MonoBehaviour
    {
        private sealed class PooledDistanceMarker
        {
            public readonly GameObject Root;
            public readonly Transform Transform;
            public readonly TMP_Text Label;

            public PooledDistanceMarker(GameObject root)
            {
                Root = root;
                Transform = root.transform;
                Label = root.GetComponentInChildren<TMP_Text>(true);
            }
        }

        private const int CoinPrewarmCount = 24;
        private const int CoinMaxPoolSize = 128;
        private const int ElementPrewarmCount = 6;
        private const int ElementMaxPoolSize = 32;

        [SerializeField] private SlingBalanceSO _balance;
        [SerializeField] private GameObject _coinPrefab;
        [SerializeField] private GameObject _boostRingPrefab;
        [SerializeField] private GameObject _springPadPrefab;
        [SerializeField] private GameObject _dummyPrefab;
        [SerializeField] private GameObject _mudZonePrefab;
        [SerializeField] private GameObject _flyingKeeperPrefab;
        [SerializeField] private GameObject _distanceMarkerPrefab;
        [SerializeField] private GameObject _bestFlagPrefab;
        [SerializeField] private float _groundSurfaceY = -3.0f;

        // Cached prefab components (resolved once on initialization, avoiding GetComponent on every spawn)
        private CoinPickup _coinPrefabComp;
        private BoostRingTrigger _boostRingPrefabComp;
        private SpringPadTrigger _springPadPrefabComp;
        private DummyDefenderObstacle _dummyPrefabComp;
        private MudZoneTrigger _mudZonePrefabComp;
        private FlyingKeeperObstacle _flyingKeeperPrefabComp;

        // Unity ObjectPools for zero-GC spawning during ball flight
        private ObjectPool<CoinPickup> _coinPool;
        private ObjectPool<BoostRingTrigger> _boostPool;
        private ObjectPool<SpringPadTrigger> _springPool;
        private ObjectPool<DummyDefenderObstacle> _dummyPool;
        private ObjectPool<MudZoneTrigger> _mudPool;
        private ObjectPool<FlyingKeeperObstacle> _keeperPool;
        private ObjectPool<PooledDistanceMarker> _markerPool;
        private bool _poolsInitialized;

        // Active pooled items currently placed in the world
        private readonly List<CoinPickup> _activeCoins = new List<CoinPickup>(64);
        private readonly List<BoostRingTrigger> _activeBoosts = new List<BoostRingTrigger>(16);
        private readonly List<SpringPadTrigger> _activeSprings = new List<SpringPadTrigger>(16);
        private readonly List<DummyDefenderObstacle> _activeDummies = new List<DummyDefenderObstacle>(16);
        private readonly List<MudZoneTrigger> _activeMuds = new List<MudZoneTrigger>(16);
        private readonly List<FlyingKeeperObstacle> _activeKeepers = new List<FlyingKeeperObstacle>(16);
        private readonly List<PooledDistanceMarker> _activeMarkers = new List<PooledDistanceMarker>(16);

        // Ground X occupancy list enforcing >= 5.5m anti-overlap across SpringPad, DummyDefender, MudZone, DistanceMarker
        private readonly List<float> _occupiedGroundXs = new List<float>(64);

        // Reusable BestFlag instance & cached label
        private GameObject _bestFlagInstance;
        private Transform _bestFlagTransform;
        private TMP_Text _bestFlagLabel;

        private float _nextMarkerX;
        private float _nextCoinArcX;
        private float _nextBoostX;
        private float _nextSpringX;
        private float _nextDummyX;
        private float _nextMudX;
        private float _nextKeeperX;
        private Action<int> _onCoinCollected;

        private void Awake()
        {
            if (_balance == null)
            {
                _balance = Resources.Load<SlingBalanceSO>("SlingBalanceConfig");
            }

            EnsurePoolsInitialized(prewarm: true);
            EnsureBestFlagCached();
        }

        private void OnDestroy()
        {
            _coinPool?.Clear();
            _boostPool?.Clear();
            _springPool?.Clear();
            _dummyPool?.Clear();
            _mudPool?.Clear();
            _keeperPool?.Clear();
            _markerPool?.Clear();
        }

        public void ResetWorld(float bestDistance, Action<int> onCoinCollected)
        {
            _onCoinCollected = onCoinCollected;
            EnsurePoolsInitialized(prewarm: false);
            ClearSpawned();

            if (_balance == null) return;

            _nextMarkerX = _balance.MarkerIntervalMeters;
            _nextCoinArcX = 10f;
            _nextBoostX = _balance.BoostRingInterval;
            _nextSpringX = 18f;
            _nextDummyX = _balance.DummyStartDistance;
            _nextMudX = _balance.MudStartDistance;
            _nextKeeperX = _balance.KeeperStartDistance;

            if (bestDistance >= 5f && _bestFlagPrefab != null)
            {
                EnsureBestFlagCached();
                if (_bestFlagInstance != null)
                {
                    _bestFlagTransform.SetPositionAndRotation(
                        new Vector3(bestDistance, _groundSurfaceY + 1.1f, 0f),
                        Quaternion.identity);
                    if (_bestFlagLabel != null)
                    {
                        _bestFlagLabel.SetText("BEST\n{0:0}m", bestDistance);
                    }
                    _bestFlagInstance.SetActive(true);
                }
            }
        }

        public void UpdateSpawning(float ballX)
        {
            if (_balance == null) return;

            EnsurePoolsInitialized(prewarm: false);

            float horizon = ballX + _balance.SpawnAheadDistance;

            SpawnMarkers(horizon);
            SpawnCoinArcs(horizon);
            SpawnBoostRings(horizon);
            SpawnSpringPads(horizon);
            SpawnDummies(horizon);
            SpawnMudZones(horizon);
            SpawnFlyingKeepers(horizon);
            DespawnBehind(ballX - _balance.DespawnBehindDistance);
        }

        private float GetMinGroundSpacing()
        {
            float configured = _balance != null ? _balance.MinGroundObstacleSpacing : 6.0f;
            return Mathf.Max(SlingCalculator.HardMinGroundSpacing, configured);
        }

        private void SpawnMarkers(float horizon)
        {
            float minSpacing = GetMinGroundSpacing();
            float markerStep = Mathf.Max(minSpacing, _balance.MarkerIntervalMeters);

            while (_nextMarkerX <= horizon)
            {
                float spawnX = SlingCalculator.ResolveGroundSpawnX(
                    _nextMarkerX,
                    _occupiedGroundXs,
                    minSpacing,
                    reserveMarkerMultiples: false,
                    markerInterval: 0f);

                if (spawnX > horizon)
                {
                    _nextMarkerX = spawnX;
                    break;
                }

                if (_markerPool != null)
                {
                    PooledDistanceMarker marker = _markerPool.Get();
                    marker.Transform.SetPositionAndRotation(
                        new Vector3(spawnX, _groundSurfaceY + 0.65f, 0f),
                        Quaternion.identity);

                    if (marker.Label != null)
                    {
                        marker.Label.SetText("{0:0}m", spawnX);
                    }

                    _activeMarkers.Add(marker);
                    _occupiedGroundXs.Add(spawnX);
                }

                _nextMarkerX = Mathf.Max(_nextMarkerX + markerStep, spawnX + minSpacing);
            }
        }

        private void SpawnCoinArcs(float horizon)
        {
            while (_nextCoinArcX <= horizon)
            {
                if (_coinPool != null)
                {
                    const int arcCount = 4;
                    float arcPeak = UnityEngine.Random.Range(2.4f, 5.8f);
                    for (int i = 0; i < arcCount; i++)
                    {
                        float t = (float)i / (arcCount - 1);
                        float x = _nextCoinArcX + i * 1.6f;
                        float y = _groundSurfaceY + 1.4f + Mathf.Sin(t * Mathf.PI) * arcPeak;

                        CoinPickup pickup = _coinPool.Get();
                        pickup.transform.SetPositionAndRotation(new Vector3(x, y, 0f), Quaternion.identity);
                        pickup.Initialize(_balance.CoinValue, _onCoinCollected);
                        _activeCoins.Add(pickup);
                    }
                }

                _nextCoinArcX += UnityEngine.Random.Range(_balance.CoinArcSpacingMin, _balance.CoinArcSpacingMax);
            }
        }

        private void SpawnBoostRings(float horizon)
        {
            while (_nextBoostX <= horizon)
            {
                if (_boostPool != null)
                {
                    float y = _groundSurfaceY + UnityEngine.Random.Range(2.5f, 6.0f);
                    BoostRingTrigger trigger = _boostPool.Get();
                    trigger.transform.SetPositionAndRotation(new Vector3(_nextBoostX, y, 0f), Quaternion.identity);
                    trigger.Initialize(_balance.BoostSpeedAdd, _balance.BoostUpwardLift);
                    _activeBoosts.Add(trigger);
                }

                _nextBoostX += Mathf.Max(12f, _balance.BoostRingInterval) + UnityEngine.Random.Range(-4f, 6f);
            }
        }

        private void SpawnSpringPads(float horizon)
        {
            float minSpacing = GetMinGroundSpacing();
            float markerStep = Mathf.Max(minSpacing, _balance.MarkerIntervalMeters);

            while (_nextSpringX <= horizon)
            {
                float spawnX = SlingCalculator.ResolveGroundSpawnX(
                    _nextSpringX,
                    _occupiedGroundXs,
                    minSpacing,
                    reserveMarkerMultiples: true,
                    markerInterval: markerStep);

                if (spawnX > horizon)
                {
                    _nextSpringX = spawnX;
                    break;
                }

                if (_springPool != null)
                {
                    SpringPadTrigger pad = _springPool.Get();
                    pad.transform.SetPositionAndRotation(
                        new Vector3(spawnX, _groundSurfaceY + 0.16f, 0f),
                        Quaternion.identity);
                    pad.Initialize(_balance.SpringPadUpwardSpeed, _balance.SpringPadForwardBoost);
                    _activeSprings.Add(pad);
                    _occupiedGroundXs.Add(spawnX);
                }

                _nextSpringX = spawnX + Mathf.Max(14f, _balance.SpringPadInterval) + UnityEngine.Random.Range(-3f, 8f);
            }
        }

        private void SpawnDummies(float horizon)
        {
            float minSpacing = GetMinGroundSpacing();
            float markerStep = Mathf.Max(minSpacing, _balance.MarkerIntervalMeters);

            while (_nextDummyX <= horizon)
            {
                float spawnX = SlingCalculator.ResolveGroundSpawnX(
                    _nextDummyX,
                    _occupiedGroundXs,
                    minSpacing,
                    reserveMarkerMultiples: true,
                    markerInterval: markerStep);

                if (spawnX > horizon)
                {
                    _nextDummyX = spawnX;
                    break;
                }

                if (_dummyPool != null)
                {
                    DummyDefenderObstacle dummy = _dummyPool.Get();
                    dummy.transform.SetPositionAndRotation(
                        new Vector3(spawnX, _groundSurfaceY + 0.85f, 0f),
                        Quaternion.identity);
                    dummy.Initialize(_balance.DummyHorizontalMultiplier);
                    _activeDummies.Add(dummy);
                    _occupiedGroundXs.Add(spawnX);
                }

                _nextDummyX = spawnX + Mathf.Max(14f, _balance.DummyInterval) + UnityEngine.Random.Range(-3f, 7f);
            }
        }

        private void SpawnMudZones(float horizon)
        {
            float minSpacing = GetMinGroundSpacing();
            float markerStep = Mathf.Max(minSpacing, _balance.MarkerIntervalMeters);

            while (_nextMudX <= horizon)
            {
                float spawnX = SlingCalculator.ResolveGroundSpawnX(
                    _nextMudX,
                    _occupiedGroundXs,
                    minSpacing,
                    reserveMarkerMultiples: true,
                    markerInterval: markerStep);

                if (spawnX > horizon)
                {
                    _nextMudX = spawnX;
                    break;
                }

                if (_mudPool != null)
                {
                    MudZoneTrigger mud = _mudPool.Get();
                    mud.transform.SetPositionAndRotation(
                        new Vector3(spawnX, _groundSurfaceY + 0.08f, 0f),
                        Quaternion.identity);
                    mud.Initialize();
                    _activeMuds.Add(mud);
                    _occupiedGroundXs.Add(spawnX);
                }

                _nextMudX = spawnX + Mathf.Max(18f, _balance.MudInterval) + UnityEngine.Random.Range(-4f, 9f);
            }
        }

        private void SpawnFlyingKeepers(float horizon)
        {
            while (_nextKeeperX <= horizon)
            {
                if (_keeperPool != null)
                {
                    float baseY = _groundSurfaceY + UnityEngine.Random.Range(3.2f, 5.2f);
                    FlyingKeeperObstacle keeper = _keeperPool.Get();
                    keeper.transform.SetPositionAndRotation(new Vector3(_nextKeeperX, baseY, 0f), Quaternion.identity);
                    keeper.Initialize(_balance.KeeperHorizontalMultiplier, baseY);
                    _activeKeepers.Add(keeper);
                }

                _nextKeeperX += Mathf.Max(22f, _balance.KeeperInterval) + UnityEngine.Random.Range(-5f, 10f);
            }
        }

        private void DespawnBehind(float despawnX)
        {
            for (int i = _activeCoins.Count - 1; i >= 0; i--)
            {
                CoinPickup item = _activeCoins[i];
                if (item == null)
                {
                    RemoveAtSwapBack(_activeCoins, i);
                    continue;
                }
                if (!item.gameObject.activeSelf || item.transform.position.x < despawnX)
                {
                    _coinPool.Release(item);
                    RemoveAtSwapBack(_activeCoins, i);
                }
            }

            for (int i = _activeBoosts.Count - 1; i >= 0; i--)
            {
                BoostRingTrigger item = _activeBoosts[i];
                if (item == null)
                {
                    RemoveAtSwapBack(_activeBoosts, i);
                    continue;
                }
                if (!item.gameObject.activeSelf || item.transform.position.x < despawnX)
                {
                    _boostPool.Release(item);
                    RemoveAtSwapBack(_activeBoosts, i);
                }
            }

            for (int i = _activeSprings.Count - 1; i >= 0; i--)
            {
                SpringPadTrigger item = _activeSprings[i];
                if (item == null)
                {
                    RemoveAtSwapBack(_activeSprings, i);
                    continue;
                }
                if (item.transform.position.x < despawnX)
                {
                    _springPool.Release(item);
                    RemoveAtSwapBack(_activeSprings, i);
                }
            }

            float dummyFallCutoffY = _groundSurfaceY - 15f;
            for (int i = _activeDummies.Count - 1; i >= 0; i--)
            {
                DummyDefenderObstacle item = _activeDummies[i];
                if (item == null)
                {
                    RemoveAtSwapBack(_activeDummies, i);
                    continue;
                }
                Vector3 pos = item.transform.position;
                if (pos.x < despawnX || pos.y < dummyFallCutoffY)
                {
                    _dummyPool.Release(item);
                    RemoveAtSwapBack(_activeDummies, i);
                }
            }

            for (int i = _activeMuds.Count - 1; i >= 0; i--)
            {
                MudZoneTrigger item = _activeMuds[i];
                if (item == null)
                {
                    RemoveAtSwapBack(_activeMuds, i);
                    continue;
                }
                if (item.transform.position.x < despawnX)
                {
                    _mudPool.Release(item);
                    RemoveAtSwapBack(_activeMuds, i);
                }
            }

            for (int i = _activeKeepers.Count - 1; i >= 0; i--)
            {
                FlyingKeeperObstacle item = _activeKeepers[i];
                if (item == null)
                {
                    RemoveAtSwapBack(_activeKeepers, i);
                    continue;
                }
                if (!item.gameObject.activeSelf || item.transform.position.x < despawnX)
                {
                    _keeperPool.Release(item);
                    RemoveAtSwapBack(_activeKeepers, i);
                }
            }

            for (int i = _activeMarkers.Count - 1; i >= 0; i--)
            {
                PooledDistanceMarker item = _activeMarkers[i];
                if (item == null || item.Root == null)
                {
                    RemoveAtSwapBack(_activeMarkers, i);
                    continue;
                }
                if (item.Transform.position.x < despawnX)
                {
                    _markerPool.Release(item);
                    RemoveAtSwapBack(_activeMarkers, i);
                }
            }

            float occupyPruneCutoff = despawnX - GetMinGroundSpacing();
            for (int i = _occupiedGroundXs.Count - 1; i >= 0; i--)
            {
                if (_occupiedGroundXs[i] < occupyPruneCutoff)
                {
                    RemoveAtSwapBack(_occupiedGroundXs, i);
                }
            }
        }

        private void ClearSpawned()
        {
            ReleaseAll(_activeCoins, _coinPool);
            ReleaseAll(_activeBoosts, _boostPool);
            ReleaseAll(_activeSprings, _springPool);
            ReleaseAll(_activeDummies, _dummyPool);
            ReleaseAll(_activeMuds, _mudPool);
            ReleaseAll(_activeKeepers, _keeperPool);

            for (int i = 0; i < _activeMarkers.Count; i++)
            {
                PooledDistanceMarker marker = _activeMarkers[i];
                if (marker != null && marker.Root != null && _markerPool != null)
                {
                    _markerPool.Release(marker);
                }
            }
            _activeMarkers.Clear();

            _occupiedGroundXs.Clear();

            if (_bestFlagInstance != null)
            {
                _bestFlagInstance.SetActive(false);
            }
        }

        private void EnsurePoolsInitialized(bool prewarm)
        {
            if (_poolsInitialized) return;
            _poolsInitialized = true;

            _coinPrefabComp = _coinPrefab != null ? _coinPrefab.GetComponent<CoinPickup>() : null;
            _boostRingPrefabComp = _boostRingPrefab != null ? _boostRingPrefab.GetComponent<BoostRingTrigger>() : null;
            _springPadPrefabComp = _springPadPrefab != null ? _springPadPrefab.GetComponent<SpringPadTrigger>() : null;
            _dummyPrefabComp = _dummyPrefab != null ? _dummyPrefab.GetComponent<DummyDefenderObstacle>() : null;
            _mudZonePrefabComp = _mudZonePrefab != null ? _mudZonePrefab.GetComponent<MudZoneTrigger>() : null;
            _flyingKeeperPrefabComp = _flyingKeeperPrefab != null ? _flyingKeeperPrefab.GetComponent<FlyingKeeperObstacle>() : null;

            if (_coinPrefabComp != null)
            {
                _coinPool = new ObjectPool<CoinPickup>(
                    createFunc: () => Instantiate(_coinPrefabComp, transform),
                    actionOnGet: item => { item.ResetState(); item.gameObject.SetActive(true); },
                    actionOnRelease: ReleaseComponent,
                    actionOnDestroy: DestroyComponent,
                    collectionCheck: true,
                    defaultCapacity: CoinPrewarmCount,
                    maxSize: CoinMaxPoolSize);
            }

            if (_boostRingPrefabComp != null)
            {
                _boostPool = new ObjectPool<BoostRingTrigger>(
                    createFunc: () => Instantiate(_boostRingPrefabComp, transform),
                    actionOnGet: item => { item.ResetState(); item.gameObject.SetActive(true); },
                    actionOnRelease: ReleaseComponent,
                    actionOnDestroy: DestroyComponent,
                    collectionCheck: true,
                    defaultCapacity: ElementPrewarmCount,
                    maxSize: ElementMaxPoolSize);
            }

            if (_springPadPrefabComp != null)
            {
                _springPool = new ObjectPool<SpringPadTrigger>(
                    createFunc: () => Instantiate(_springPadPrefabComp, transform),
                    actionOnGet: item => { item.ResetState(); item.gameObject.SetActive(true); },
                    actionOnRelease: ReleaseComponent,
                    actionOnDestroy: DestroyComponent,
                    collectionCheck: true,
                    defaultCapacity: ElementPrewarmCount,
                    maxSize: ElementMaxPoolSize);
            }

            if (_dummyPrefabComp != null)
            {
                _dummyPool = new ObjectPool<DummyDefenderObstacle>(
                    createFunc: () => Instantiate(_dummyPrefabComp, transform),
                    actionOnGet: item => { item.ResetState(); item.gameObject.SetActive(true); },
                    actionOnRelease: ReleaseComponent,
                    actionOnDestroy: DestroyComponent,
                    collectionCheck: true,
                    defaultCapacity: ElementPrewarmCount,
                    maxSize: ElementMaxPoolSize);
            }

            if (_mudZonePrefabComp != null)
            {
                _mudPool = new ObjectPool<MudZoneTrigger>(
                    createFunc: () => Instantiate(_mudZonePrefabComp, transform),
                    actionOnGet: item => { item.ResetState(); item.gameObject.SetActive(true); },
                    actionOnRelease: ReleaseComponent,
                    actionOnDestroy: DestroyComponent,
                    collectionCheck: true,
                    defaultCapacity: ElementPrewarmCount,
                    maxSize: ElementMaxPoolSize);
            }

            if (_flyingKeeperPrefabComp != null)
            {
                _keeperPool = new ObjectPool<FlyingKeeperObstacle>(
                    createFunc: () => Instantiate(_flyingKeeperPrefabComp, transform),
                    actionOnGet: item => { item.ResetState(); item.gameObject.SetActive(true); },
                    actionOnRelease: ReleaseComponent,
                    actionOnDestroy: DestroyComponent,
                    collectionCheck: true,
                    defaultCapacity: ElementPrewarmCount,
                    maxSize: ElementMaxPoolSize);
            }

            if (_distanceMarkerPrefab != null)
            {
                _markerPool = new ObjectPool<PooledDistanceMarker>(
                    createFunc: () => new PooledDistanceMarker(Instantiate(_distanceMarkerPrefab, transform)),
                    actionOnGet: item => item.Root.SetActive(true),
                    actionOnRelease: item => { if (item != null && item.Root != null) item.Root.SetActive(false); },
                    actionOnDestroy: item => { if (item != null && item.Root != null) Destroy(item.Root); },
                    collectionCheck: true,
                    defaultCapacity: ElementPrewarmCount,
                    maxSize: ElementMaxPoolSize);
            }

            if (prewarm)
            {
                PrewarmPool(_coinPool, _activeCoins, CoinPrewarmCount);
                PrewarmPool(_boostPool, _activeBoosts, ElementPrewarmCount);
                PrewarmPool(_springPool, _activeSprings, ElementPrewarmCount);
                PrewarmPool(_dummyPool, _activeDummies, ElementPrewarmCount);
                PrewarmPool(_mudPool, _activeMuds, ElementPrewarmCount);
                PrewarmPool(_keeperPool, _activeKeepers, ElementPrewarmCount);
                PrewarmPool(_markerPool, _activeMarkers, ElementPrewarmCount);
            }
        }

        private void EnsureBestFlagCached()
        {
            if (_bestFlagInstance != null || _bestFlagPrefab == null) return;

            _bestFlagInstance = Instantiate(_bestFlagPrefab, transform);
            _bestFlagTransform = _bestFlagInstance.transform;
            _bestFlagLabel = _bestFlagInstance.GetComponentInChildren<TMP_Text>(true);
            _bestFlagInstance.SetActive(false);
        }

        private static void PrewarmPool<T>(ObjectPool<T> pool, List<T> buffer, int count) where T : class
        {
            if (pool == null || count <= 0) return;

            buffer.Clear();
            for (int i = 0; i < count; i++)
            {
                buffer.Add(pool.Get());
            }
            for (int i = 0; i < buffer.Count; i++)
            {
                pool.Release(buffer[i]);
            }
            buffer.Clear();
        }

        private static void ReleaseAll<T>(List<T> activeList, ObjectPool<T> pool) where T : Component
        {
            if (pool != null)
            {
                for (int i = 0; i < activeList.Count; i++)
                {
                    T item = activeList[i];
                    if (item != null)
                    {
                        pool.Release(item);
                    }
                }
            }
            activeList.Clear();
        }

        private static void ReleaseComponent<T>(T item) where T : Component
        {
            if (item != null)
            {
                item.gameObject.SetActive(false);
            }
        }

        private static void DestroyComponent<T>(T item) where T : Component
        {
            if (item != null)
            {
                Destroy(item.gameObject);
            }
        }

        private static void RemoveAtSwapBack<T>(List<T> list, int index)
        {
            int last = list.Count - 1;
            if (index < last)
            {
                list[index] = list[last];
            }
            list.RemoveAt(last);
        }
    }
}
