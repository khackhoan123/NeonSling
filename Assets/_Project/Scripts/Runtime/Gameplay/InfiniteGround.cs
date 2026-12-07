using UnityEngine;

namespace NeonSling.Runtime.Gameplay
{
    public sealed class InfiniteGround : MonoBehaviour
    {
        [SerializeField] private Transform[] _segments;
        [SerializeField] private float _segmentWidth = 40f;
        [SerializeField] private float _groundY = -3.5f;

        public void ResetGround()
        {
            if (_segments == null || _segments.Length == 0)
            {
                return;
            }

            for (int i = 0; i < _segments.Length; i++)
            {
                if (_segments[i] == null) continue;
                float x = (i - 1) * _segmentWidth;
                _segments[i].position = new Vector3(x, _groundY, 0f);
            }
        }

        public void UpdateGround(float ballX)
        {
            if (_segments == null || _segments.Length == 0)
            {
                return;
            }

            float maxX = float.MinValue;
            for (int i = 0; i < _segments.Length; i++)
            {
                if (_segments[i] != null && _segments[i].position.x > maxX)
                {
                    maxX = _segments[i].position.x;
                }
            }

            for (int i = 0; i < _segments.Length; i++)
            {
                Transform seg = _segments[i];
                if (seg == null) continue;

                if (seg.position.x + _segmentWidth * 1.5f < ballX)
                {
                    maxX += _segmentWidth;
                    seg.position = new Vector3(maxX, _groundY, 0f);
                }
            }
        }
    }
}
