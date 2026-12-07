using UnityEngine;

namespace NeonSling.Runtime.Feedback
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class ProceduralSfxPlayer : MonoBehaviour
    {
        [SerializeField] private AudioSource _audioSource;
        private bool _isMuted;

        public bool IsMuted => _isMuted;

        public bool ToggleMute()
        {
            SetMuted(!_isMuted);
            return _isMuted;
        }

        public void SetMuted(bool muted)
        {
            _isMuted = muted;
            if (_audioSource != null)
            {
                _audioSource.mute = muted;
            }
            PlayerPrefs.SetInt("NeonSling_Muted", muted ? 1 : 0);
        }

        private AudioClip _launchClip;
        private AudioClip _perfectClip;
        private AudioClip _bounceClip;
        private AudioClip _coinClip;
        private AudioClip _boostClip;
        private AudioClip _springClip;
        private AudioClip _hitClip;
        private AudioClip _upgradeClip;

        private void Awake()
        {
            if (_audioSource == null) _audioSource = GetComponent<AudioSource>();
            _isMuted = PlayerPrefs.GetInt("NeonSling_Muted", 0) == 1;
            if (_audioSource != null) _audioSource.mute = _isMuted;

            _launchClip = CreateSweepClip("SFX_Launch", 0.16f, 220f, 540f, 0.35f, false);
            _perfectClip = CreateSweepClip("SFX_Perfect", 0.24f, 440f, 980f, 0.45f, false);
            _bounceClip = CreateSweepClip("SFX_Bounce", 0.10f, 190f, 95f, 0.32f, true);
            _coinClip = CreateSweepClip("SFX_Coin", 0.14f, 760f, 1180f, 0.30f, false);
            _boostClip = CreateSweepClip("SFX_Boost", 0.25f, 340f, 1120f, 0.42f, true);
            _springClip = CreateSweepClip("SFX_Spring", 0.22f, 280f, 880f, 0.38f, false);
            _hitClip = CreateSweepClip("SFX_Hit", 0.15f, 220f, 75f, 0.38f, true);
            _upgradeClip = CreateSweepClip("SFX_Upgrade", 0.18f, 520f, 780f, 0.35f, false);
        }

        private void OnEnable()
        {
            GameEvents.OnBallLaunched += HandleLaunched;
            GameEvents.OnBallBounced += HandleBounced;
            GameEvents.OnCoinCollected += HandleCoin;
            GameEvents.OnBoostTriggered += HandleBoost;
            GameEvents.OnSpringPadTriggered += HandleSpring;
            GameEvents.OnObstacleHit += HandleHit;
            GameEvents.OnUpgraded += HandleUpgraded;
        }

        private void OnDisable()
        {
            GameEvents.OnBallLaunched -= HandleLaunched;
            GameEvents.OnBallBounced -= HandleBounced;
            GameEvents.OnCoinCollected -= HandleCoin;
            GameEvents.OnBoostTriggered -= HandleBoost;
            GameEvents.OnSpringPadTriggered -= HandleSpring;
            GameEvents.OnObstacleHit -= HandleHit;
            GameEvents.OnUpgraded -= HandleUpgraded;
        }

        private void HandleLaunched(Vector3 _, bool isPerfect, float __)
            => Play(isPerfect ? _perfectClip : _launchClip, 0.85f);

        private void HandleBounced(Vector3 _, float impactSpeed)
            => Play(_bounceClip, Mathf.Clamp(impactSpeed / 18f, 0.2f, 0.85f));

        private void HandleCoin(Vector3 _, int __)
            => Play(_coinClip, 0.75f);

        private void HandleBoost(Vector3 _)
            => Play(_boostClip, 0.9f);

        private void HandleSpring(Vector3 _)
            => Play(_springClip, 0.85f);

        private void HandleHit(Vector3 _, string __)
            => Play(_hitClip, 0.8f);

        private void HandleUpgraded()
            => Play(_upgradeClip, 0.8f);

        private void Play(AudioClip clip, float volume)
        {
            if (_audioSource != null && clip != null)
            {
                _audioSource.PlayOneShot(clip, volume);
            }
        }

        private static AudioClip CreateSweepClip(
            string clipName,
            float durationSeconds,
            float startFreq,
            float endFreq,
            float amplitude,
            bool useSquareWave)
        {
            const int sampleRate = 44100;
            int sampleCount = Mathf.Max(1, Mathf.RoundToInt(sampleRate * durationSeconds));
            float[] samples = new float[sampleCount];

            double phase = 0.0;
            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2.0 * System.Math.PI * freq / sampleRate;

                float wave = useSquareWave
                    ? (System.Math.Sin(phase) >= 0.0 ? 1f : -1f)
                    : (float)System.Math.Sin(phase);

                float envelope = (1f - t) * (1f - t);
                samples[i] = wave * envelope * amplitude;
            }

            AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
