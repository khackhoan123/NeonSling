using NeonSling.Runtime.Gameplay;
using UnityEngine;

namespace NeonSling.Runtime.Feedback
{
    [DefaultExecutionOrder(50)]
    public sealed class CameraFollowZoom : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private BallController _ball;
        [SerializeField] private Camera _camera;

        [Header("Follow")]
        [SerializeField] private Vector3 _offset = new Vector3(2.8f, 2.2f, -10f);
        [SerializeField] private float _aimingOffsetX = 1.25f;
        [SerializeField] private float _flightLeadSpeed = 8f;
        [SerializeField] private float _minY = 0.8f;
        [SerializeField] private float _followSmooth = 7f;

        [Header("Dynamic Zoom")]
        [SerializeField] private float _baseOrthoSize = 7.2f;
        [SerializeField] private float _maxOrthoSize = 11.5f;
        [SerializeField] private float _heightZoomFactor = 0.35f;
        [SerializeField] private float _speedZoomFactor = 0.12f;
        [SerializeField] private float _zoomSmooth = 4f;

        private void Start()
        {
            if (_target == null) return;

            transform.position = new Vector3(
                _target.position.x + _aimingOffsetX,
                Mathf.Max(_minY, _target.position.y * 0.55f + _offset.y),
                _offset.z);

            if (_camera != null)
            {
                _camera.orthographicSize = _baseOrthoSize;
            }
        }

        private void LateUpdate()
        {
            if (_target == null || _camera == null) return;

            float speed = _ball != null ? _ball.CurrentSpeed : 0f;
            float leadBlend = Mathf.Clamp01(speed / Mathf.Max(0.1f, _flightLeadSpeed));
            float activeOffsetX = Mathf.Lerp(_aimingOffsetX, _offset.x, leadBlend);

            Vector3 desiredPos = new Vector3(
                _target.position.x + activeOffsetX,
                Mathf.Max(_minY, _target.position.y * 0.55f + _offset.y),
                _offset.z);

            transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * _followSmooth);

            float heightAboveGround = Mathf.Max(0f, _target.position.y + 2.5f);
            float targetSize = Mathf.Clamp(
                _baseOrthoSize + heightAboveGround * _heightZoomFactor + speed * _speedZoomFactor,
                _baseOrthoSize,
                _maxOrthoSize);

            _camera.orthographicSize = Mathf.Lerp(_camera.orthographicSize, targetSize, Time.deltaTime * _zoomSmooth);
        }
    }
}
