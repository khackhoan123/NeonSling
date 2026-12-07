using UnityEngine;

namespace NeonSling.Runtime.Gameplay
{
    /// <summary>
    /// Stylized 2D Neon Street Soccer striker with comedic wind-up and kick animation.
    /// </summary>
    public sealed class StrikerController : MonoBehaviour
    {
        [SerializeField] private Transform _bodyPivot;
        [SerializeField] private Transform _kickingLegPivot;
        [SerializeField] private float _kickRecoverSpeed = 8f;

        private float _targetLegAngle;
        private float _targetBodyAngle;

        private SpriteRenderer[] _accentRenderers;

        public void ApplyAccent(Color accent)
        {
            if (_accentRenderers == null)
            {
                SpriteRenderer[] all = GetComponentsInChildren<SpriteRenderer>(true);
                var found = new System.Collections.Generic.List<SpriteRenderer>(2);
                for (int i = 0; i < all.Length; i++)
                {
                    string n = all[i].name;
                    if (n == "NeonBoot" || n == "Headband") found.Add(all[i]);
                }
                _accentRenderers = found.ToArray();
            }

            for (int i = 0; i < _accentRenderers.Length; i++)
            {
                if (_accentRenderers[i] != null) _accentRenderers[i].color = accent;
            }
        }

        public void ResetPose()
        {
            _targetLegAngle = 15f;
            _targetBodyAngle = 5f;
            if (_kickingLegPivot != null) _kickingLegPivot.localRotation = Quaternion.Euler(0f, 0f, _targetLegAngle);
            if (_bodyPivot != null) _bodyPivot.localRotation = Quaternion.Euler(0f, 0f, _targetBodyAngle);
        }

        public void SetWindUp(float power01)
        {
            float t = Mathf.Clamp01(power01);
            _targetLegAngle = Mathf.Lerp(18f, 82f, t);
            _targetBodyAngle = Mathf.Lerp(4f, 16f, t);

            if (_kickingLegPivot != null)
            {
                _kickingLegPivot.localRotation = Quaternion.Euler(0f, 0f, _targetLegAngle);
            }
            if (_bodyPivot != null)
            {
                _bodyPivot.localRotation = Quaternion.Euler(0f, 0f, _targetBodyAngle);
            }
        }

        public void PlayKick()
        {
            _targetLegAngle = -68f;
            _targetBodyAngle = -14f;

            if (_kickingLegPivot != null)
            {
                _kickingLegPivot.localRotation = Quaternion.Euler(0f, 0f, _targetLegAngle);
            }
            if (_bodyPivot != null)
            {
                _bodyPivot.localRotation = Quaternion.Euler(0f, 0f, _targetBodyAngle);
            }
        }

        private void Update()
        {
            if (_kickingLegPivot != null)
            {
                Quaternion targetLeg = Quaternion.Euler(0f, 0f, _targetLegAngle);
                _kickingLegPivot.localRotation = Quaternion.Lerp(
                    _kickingLegPivot.localRotation, targetLeg, Time.deltaTime * _kickRecoverSpeed);
            }

            if (_bodyPivot != null)
            {
                Quaternion targetBody = Quaternion.Euler(0f, 0f, _targetBodyAngle);
                _bodyPivot.localRotation = Quaternion.Lerp(
                    _bodyPivot.localRotation, targetBody, Time.deltaTime * _kickRecoverSpeed);
            }
        }
    }
}
