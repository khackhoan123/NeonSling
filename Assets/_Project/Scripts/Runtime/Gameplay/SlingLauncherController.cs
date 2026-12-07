using NeonSling.Runtime.Config;
using UnityEngine;

namespace NeonSling.Runtime.Gameplay
{
    /// <summary>
    /// 2D Cyber Sling-Cannon launcher replacing the legacy stickman Striker.
    /// Inclines at the launch angle (default 42 deg), pulls the ball back into the sling pocket
    /// along glowing dual energy bands during AimingState, and snaps forward with barrel recoil on Launch.
    /// Zero per-frame heap allocations.
    /// </summary>
    public sealed class SlingLauncherController : MonoBehaviour
    {
        [Header("Cannon Hierarchy")]
        [SerializeField] private Transform _barrelPivot;
        [SerializeField] private SpriteRenderer _bodyRenderer;
        [SerializeField] private SpriteRenderer _pedestalRenderer;
        [SerializeField] private Transform _upperProngTip;
        [SerializeField] private Transform _lowerProngTip;
        [SerializeField] private Transform _restPocketAnchor;

        [Header("Dual Energy Bands")]
        [SerializeField] private LineRenderer _upperBand;
        [SerializeField] private LineRenderer _lowerBand;

        [Header("Aim & Pullback Tuning")]
        [SerializeField] private float _aimAngleDegrees = 42f;
        [SerializeField] private float _maxPullbackDistance = 1.15f;
        [SerializeField] private float _idleBandWidth = 0.055f;
        [SerializeField] private float _maxBandWidth = 0.145f;

        [Header("Launch Snap & Recoil Tuning")]
        [SerializeField] private float _recoilKickBack = 0.36f;
        [SerializeField] private Vector3 _recoilPunchScale = new Vector3(0.82f, 1.20f, 1f);
        [SerializeField] private float _recoilDuration = 0.28f;
        [SerializeField] private float _snapForwardOvershoot = 0.38f;
        [SerializeField] private float _snapDuration = 0.18f;

        private Color _baseBandColor = new Color(0.18f, 0.95f, 0.88f, 1f);
        private Vector3 _barrelBaseLocalPos;
        private Vector3 _barrelBaseLocalScale = Vector3.one;
        private float _currentPower01;
        private float _recoilTimer;
        private float _snapTimer;
        private bool _isLaunched;
        private bool _initialized;

        public float AimAngleDegrees => _aimAngleDegrees;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            if (_barrelPivot == null)
            {
                Transform found = transform.Find("BarrelPivot");
                _barrelPivot = found != null ? found : transform;
            }

            _barrelBaseLocalPos = _barrelPivot.localPosition;
            _barrelBaseLocalScale = _barrelPivot.localScale;
            if (_barrelBaseLocalScale.sqrMagnitude < 0.001f)
            {
                _barrelBaseLocalScale = Vector3.one;
            }

            if (_bodyRenderer == null && _barrelPivot != null)
            {
                _bodyRenderer = _barrelPivot.GetComponentInChildren<SpriteRenderer>();
            }

            ConfigureLineRenderer(_upperBand);
            ConfigureLineRenderer(_lowerBand);
            ApplyBarrelRotation(_aimAngleDegrees);
        }

        private static void ConfigureLineRenderer(LineRenderer lr)
        {
            if (lr == null) return;
            lr.positionCount = 2;
            lr.useWorldSpace = true;
            lr.numCapVertices = 4;
            lr.alignment = LineAlignment.View;
        }

        public void SetAimAngle(float angleDegrees)
        {
            EnsureInitialized();
            _aimAngleDegrees = angleDegrees;
            ApplyBarrelRotation(_aimAngleDegrees);
        }

        public void ApplySkin(CosmeticSkinSO skin)
        {
            if (skin == null) return;
            EnsureInitialized();

            if (_bodyRenderer != null)
            {
                if (skin.PrimarySprite != null)
                {
                    _bodyRenderer.sprite = skin.PrimarySprite;
                }
                _bodyRenderer.color = skin.PrimaryColor;
            }

            if (_pedestalRenderer != null)
            {
                Color accent = skin.AccentColor;
                _pedestalRenderer.color = new Color(
                    Mathf.Lerp(0.10f, accent.r, 0.35f),
                    Mathf.Lerp(0.14f, accent.g, 0.35f),
                    Mathf.Lerp(0.24f, accent.b, 0.35f),
                    1f);
            }

            _baseBandColor = skin.EnergyBandColor.a > 0.01f ? skin.EnergyBandColor : skin.AccentColor;
            UpdateBandsVisual(_currentPower01, GetCurrentPocketWorldPosition());
        }

        public void ResetLauncher(Vector3 restBallWorldPos, float aimAngleDegrees = 42f)
        {
            EnsureInitialized();
            _aimAngleDegrees = aimAngleDegrees;
            _isLaunched = false;
            _recoilTimer = 0f;
            _snapTimer = 0f;
            _currentPower01 = 0f;

            _barrelPivot.localPosition = _barrelBaseLocalPos;
            _barrelPivot.localScale = _barrelBaseLocalScale;
            ApplyBarrelRotation(_aimAngleDegrees);

            if (_restPocketAnchor != null)
            {
                _restPocketAnchor.position = restBallWorldPos;
            }

            UpdateBandsVisual(0f, restBallWorldPos);
        }

        /// <summary>
        /// Updates sling band tension and returns the pulled-back world position for the ball while aiming.
        /// </summary>
        public Vector3 SetTension(float power01, Vector3 restBallWorldPos, bool isPerfect = false)
        {
            EnsureInitialized();
            _isLaunched = false;
            _currentPower01 = Mathf.Clamp01(power01);

            ApplyBarrelRotation(_aimAngleDegrees);

            // Slight mechanical charge vibration/compression on the barrel as power builds
            float compression = _currentPower01 * 0.08f;
            Vector2 aimDir = GetAimDirection();
            _barrelPivot.localPosition = _barrelBaseLocalPos - (Vector3)(aimDir * compression);
            _barrelPivot.localScale = new Vector3(
                _barrelBaseLocalScale.x * (1f - _currentPower01 * 0.04f),
                _barrelBaseLocalScale.y * (1f + _currentPower01 * 0.04f),
                _barrelBaseLocalScale.z);

            Vector3 pulledBallPos = restBallWorldPos - (Vector3)(aimDir * (_currentPower01 * _maxPullbackDistance));
            UpdateBandsVisual(_currentPower01, pulledBallPos, isPerfect);
            return pulledBallPos;
        }

        public void PlayLaunch(float launchPower01 = 1f)
        {
            EnsureInitialized();
            _isLaunched = true;
            _currentPower01 = Mathf.Clamp01(launchPower01);
            _recoilTimer = _recoilDuration;
            _snapTimer = _snapDuration;

            // Immediate hard recoil punch on the launch frame
            Vector2 aimDir = GetAimDirection();
            float punchStrength = Mathf.Lerp(0.65f, 1f, _currentPower01);
            _barrelPivot.localPosition = _barrelBaseLocalPos - (Vector3)(aimDir * (_recoilKickBack * punchStrength));
            _barrelPivot.localScale = new Vector3(
                _barrelBaseLocalScale.x * Mathf.Lerp(1f, _recoilPunchScale.x, punchStrength),
                _barrelBaseLocalScale.y * Mathf.Lerp(1f, _recoilPunchScale.y, punchStrength),
                _barrelBaseLocalScale.z);
        }

        private void Update()
        {
            if (!_initialized || !_isLaunched) return;

            float dt = Time.deltaTime;
            Vector2 aimDir = GetAimDirection();

            // 1. Barrel recoil recovery (damped spring feel)
            if (_recoilTimer > 0f)
            {
                _recoilTimer = Mathf.Max(0f, _recoilTimer - dt);
                float t = 1f - (_recoilTimer / Mathf.Max(0.01f, _recoilDuration));
                // Fast kickback -> slight forward settle -> rest
                float damper = Mathf.Exp(-6.5f * t) * Mathf.Cos(t * Mathf.PI * 2.2f);
                float punchStrength = Mathf.Lerp(0.65f, 1f, _currentPower01);

                _barrelPivot.localPosition = _barrelBaseLocalPos - (Vector3)(aimDir * (_recoilKickBack * punchStrength * damper));
                float scaleX = Mathf.Lerp(1f, _recoilPunchScale.x, punchStrength * damper);
                float scaleY = Mathf.Lerp(1f, _recoilPunchScale.y, punchStrength * damper);
                _barrelPivot.localScale = new Vector3(
                    _barrelBaseLocalScale.x * scaleX,
                    _barrelBaseLocalScale.y * scaleY,
                    _barrelBaseLocalScale.z);
            }
            else
            {
                _barrelPivot.localPosition = _barrelBaseLocalPos;
                _barrelPivot.localScale = _barrelBaseLocalScale;
            }

            // 2. Energy band forward snap & taut decay
            if (_snapTimer > 0f)
            {
                _snapTimer = Mathf.Max(0f, _snapTimer - dt);
                float s = 1f - (_snapTimer / Mathf.Max(0.01f, _snapDuration));
                float snapWave = Mathf.Sin(s * Mathf.PI) * (1f - s * 0.4f);
                Vector3 chordMidpoint = GetProngMidpoint();
                Vector3 snapPocketPos = chordMidpoint + (Vector3)(aimDir * (_snapForwardOvershoot * snapWave));
                float snapGlow = (1f - s) * 0.85f;
                UpdateBandsVisual(snapGlow, snapPocketPos);
            }
            else
            {
                UpdateBandsVisual(0f, GetProngMidpoint());
            }
        }

        private void ApplyBarrelRotation(float angleDegrees)
        {
            if (_barrelPivot != null)
            {
                _barrelPivot.localRotation = Quaternion.Euler(0f, 0f, angleDegrees);
            }
        }

        private Vector2 GetAimDirection()
        {
            float rad = _aimAngleDegrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        }

        private Vector3 GetUpperTipPosition()
        {
            if (_upperProngTip != null) return _upperProngTip.position;
            return _barrelPivot != null
                ? _barrelPivot.TransformPoint(new Vector3(0.75f, 0.42f, 0f))
                : transform.position + new Vector3(0.5f, 0.5f, 0f);
        }

        private Vector3 GetLowerTipPosition()
        {
            if (_lowerProngTip != null) return _lowerProngTip.position;
            return _barrelPivot != null
                ? _barrelPivot.TransformPoint(new Vector3(0.75f, -0.42f, 0f))
                : transform.position + new Vector3(0.5f, -0.3f, 0f);
        }

        private Vector3 GetProngMidpoint()
        {
            return (GetUpperTipPosition() + GetLowerTipPosition()) * 0.5f;
        }

        private Vector3 GetCurrentPocketWorldPosition()
        {
            if (_restPocketAnchor != null && !_isLaunched)
            {
                Vector2 aimDir = GetAimDirection();
                return _restPocketAnchor.position - (Vector3)(aimDir * (_currentPower01 * _maxPullbackDistance));
            }
            return GetProngMidpoint();
        }

        private void UpdateBandsVisual(float intensity01, Vector3 pocketWorldPos, bool isPerfect = false)
        {
            float t = Mathf.Clamp01(intensity01);
            float width = Mathf.Lerp(_idleBandWidth, _maxBandWidth, t);

            // Brighten toward hot white-neon core as tension increases (and flash electric white-gold in Perfect zone)
            Color activeColor = Color.Lerp(_baseBandColor, Color.white, t * 0.58f);
            if (isPerfect)
            {
                activeColor = Color.Lerp(activeColor, new Color(1f, 0.98f, 0.78f, 1f), 0.55f);
                width *= 1.18f;
            }
            activeColor.a = Mathf.Lerp(0.65f, 1f, t);

            Color tipColor = _baseBandColor;
            tipColor.a = Mathf.Lerp(0.8f, 1f, t);

            Vector3 upperTip = GetUpperTipPosition();
            Vector3 lowerTip = GetLowerTipPosition();

            ApplyBandLine(_upperBand, upperTip, pocketWorldPos, width, tipColor, activeColor);
            ApplyBandLine(_lowerBand, lowerTip, pocketWorldPos, width, tipColor, activeColor);
        }

        private static void ApplyBandLine(
            LineRenderer lr,
            Vector3 startPos,
            Vector3 endPos,
            float width,
            Color startColor,
            Color endColor)
        {
            if (lr == null) return;
            if (lr.positionCount != 2) lr.positionCount = 2;

            lr.startWidth = width;
            lr.endWidth = width * 0.88f;
            lr.startColor = startColor;
            lr.endColor = endColor;
            lr.SetPosition(0, startPos);
            lr.SetPosition(1, endPos);
        }
    }
}
