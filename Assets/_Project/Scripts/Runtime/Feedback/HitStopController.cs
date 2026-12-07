using System.Collections;
using NeonSling.Runtime.Config;
using UnityEngine;

namespace NeonSling.Runtime.Feedback
{
    /// <summary>
    /// Brief realtime freeze-frame on big kicks for tactile impact feel.
    /// Preserves pre-freeze timeScale and respects active Pause states.
    /// </summary>
    public sealed class HitStopController : MonoBehaviour
    {
        [SerializeField] private SlingBalanceSO _balance;
        [SerializeField] private float _duration = 0.07f;

        private Coroutine _activeCoroutine;
        private WaitForSecondsRealtime _normalWait;
        private WaitForSecondsRealtime _perfectWait;
        private float _cachedBaseDuration = -1f;
        private float _savedTimeScale = 1f;
        private bool _isFreezing;

        private void Awake()
        {
            if (_balance == null)
            {
                _balance = Resources.Load<SlingBalanceSO>("SlingBalanceConfig");
            }

            RebuildWaitInstructions();
        }

        private void OnEnable()
        {
            GameEvents.OnBallLaunched += HandleBallLaunched;
        }

        private void OnDisable()
        {
            GameEvents.OnBallLaunched -= HandleBallLaunched;
            if (_activeCoroutine != null)
            {
                StopCoroutine(_activeCoroutine);
                _activeCoroutine = null;
            }

            if (_isFreezing)
            {
                if (Mathf.Approximately(Time.timeScale, 0f))
                {
                    Time.timeScale = _savedTimeScale;
                }
                _isFreezing = false;
            }
        }

        private void HandleBallLaunched(Vector3 _, bool isPerfect, float __)
        {
            if (!_isFreezing)
            {
                // Respect active Pause state (do not freeze or unpause if already paused externally).
                if (Time.timeScale <= 0f)
                {
                    return;
                }

                _savedTimeScale = Time.timeScale;
            }

            RebuildWaitInstructions();

            if (_activeCoroutine != null)
            {
                StopCoroutine(_activeCoroutine);
            }

            _activeCoroutine = StartCoroutine(RunHitStop(isPerfect));
        }

        private IEnumerator RunHitStop(bool isPerfect)
        {
            _isFreezing = true;
            Time.timeScale = 0f;

            yield return isPerfect ? _perfectWait : _normalWait;

            // Only restore _savedTimeScale if nothing else changed Time.timeScale while frozen.
            if (Mathf.Approximately(Time.timeScale, 0f))
            {
                Time.timeScale = _savedTimeScale;
            }

            _isFreezing = false;
            _activeCoroutine = null;
        }

        private void RebuildWaitInstructions()
        {
            float baseDuration = _balance != null ? _balance.HitStopDuration : _duration;
            baseDuration = Mathf.Max(0.005f, baseDuration);

            if (_normalWait != null && Mathf.Approximately(baseDuration, _cachedBaseDuration))
            {
                return;
            }

            _cachedBaseDuration = baseDuration;
            _normalWait = new WaitForSecondsRealtime(baseDuration);
            _perfectWait = new WaitForSecondsRealtime(baseDuration * 1.15f);
        }
    }
}
