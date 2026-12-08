using UnityEngine;

namespace NeonSling.Runtime.Feedback
{
    /// <summary>
    /// Seamless parallax night stadium backdrop (floodlights and distant stands).
    /// Follows the smooth CameraRig transform rather than the shaken Camera child to prevent backdrop jitter.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class ParallaxStadiumBackground : MonoBehaviour
    {
        [System.Serializable]
        public sealed class ParallaxLayer
        {
            public Transform[] Segments;
            public float SegmentWidth = 30f;
            public float ParallaxFactor = 0.25f;
            public float VerticalParallaxFactor = 0f;
            public float BaseY = 2.5f;
            public float ZDepth = 5f;
        }

        [Tooltip("Assign CameraRig (smooth follow root) instead of Main Camera so CameraShake does not jitter distant layers.")]
        [SerializeField] private Transform _cameraTransform;
        [SerializeField] private ParallaxLayer[] _layers;

        private Vector3 _initialCamPos;

        private void Start()
        {
            ResolveSmoothFollowTransform();

            if (_cameraTransform != null)
            {
                _initialCamPos = _cameraTransform.position;
            }
        }

        public void SetFollowTransform(Transform followTransform)
        {
            _cameraTransform = followTransform;
            if (_cameraTransform != null)
            {
                _initialCamPos = _cameraTransform.position;
            }
        }

        private void ResolveSmoothFollowTransform()
        {
            if (_cameraTransform != null)
            {
                // If mistakenly wired to the shaken child Main Camera, promote to its smooth CameraRig parent.
                if (_cameraTransform.TryGetComponent<CameraShake>(out _) && _cameraTransform.parent != null)
                {
                    _cameraTransform = _cameraTransform.parent;
                }
                return;
            }

            CameraFollowZoom rig = FindAnyObjectByType<CameraFollowZoom>();
            if (rig != null)
            {
                _cameraTransform = rig.transform;
                return;
            }

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                _cameraTransform = mainCam.transform.parent != null && mainCam.TryGetComponent<CameraShake>(out _)
                    ? mainCam.transform.parent
                    : mainCam.transform;
            }
        }

        private void LateUpdate()
        {
            if (_cameraTransform == null || _layers == null) return;

            float camX = _cameraTransform.position.x;
            float deltaX = camX - _initialCamPos.x;
            float deltaY = _cameraTransform.position.y - _initialCamPos.y;

            for (int l = 0; l < _layers.Length; l++)
            {
                ParallaxLayer layer = _layers[l];
                if (layer.Segments == null || layer.Segments.Length == 0) continue;

                float scrollOffset = deltaX * (1f - layer.ParallaxFactor);
                float width = Mathf.Max(1f, layer.SegmentWidth);
                float totalSpan = width * layer.Segments.Length;
                float halfSpan = totalSpan * 0.5f;
                float layerY = layer.BaseY + deltaY * layer.VerticalParallaxFactor;

                for (int i = 0; i < layer.Segments.Length; i++)
                {
                    Transform seg = layer.Segments[i];
                    if (seg == null) continue;

                    float baseX = (i - 1) * width + scrollOffset;
                    float diff = camX - baseX;
                    if (Mathf.Abs(diff) > halfSpan)
                    {
                        float wraps = Mathf.Round(diff / totalSpan);
                        baseX += wraps * totalSpan;
                    }

                    seg.position = new Vector3(baseX, layerY, layer.ZDepth);
                }
            }
        }
    }
}
