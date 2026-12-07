using NeonSling.Runtime.Config;
using NeonSling.Runtime.Feedback;
using UnityEngine;

namespace NeonSling.Runtime.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class BallController : MonoBehaviour
    {
        [SerializeField] private Rigidbody2D _rb;
        [SerializeField] private CircleCollider2D _circleCollider;
        [SerializeField] private TrailRenderer _trail;
        [SerializeField] private PhysicsMaterial2D _basePhysicsMaterial;

        private PhysicsMaterial2D _runtimeMaterial;
        private SlingBalanceSO _balance;
        private bool _isGrounded;
        private int _mudOverlapCount;

        public float CurrentSpeed => _rb != null ? _rb.linearVelocity.magnitude : 0f;
        public Vector2 CurrentVelocity => _rb != null ? _rb.linearVelocity : Vector2.zero;
        public bool IsGrounded => _isGrounded;

        private void Awake()
        {
            if (_rb == null) _rb = GetComponent<Rigidbody2D>();
            if (_circleCollider == null) _circleCollider = GetComponent<CircleCollider2D>();
            if (_trail == null) _trail = GetComponentInChildren<TrailRenderer>();

            _runtimeMaterial = _basePhysicsMaterial != null
                ? new PhysicsMaterial2D("RuntimeBallMat")
                {
                    bounciness = _basePhysicsMaterial.bounciness,
                    friction = _basePhysicsMaterial.friction
                }
                : new PhysicsMaterial2D("RuntimeBallMat")
                {
                    bounciness = 0.56f,
                    friction = 0.08f
                };

            _circleCollider.sharedMaterial = _runtimeMaterial;
        }

        public void ConfigureBalance(SlingBalanceSO balance)
        {
            _balance = balance;
        }

        public void ResetToStart(Vector3 startPosition, float bounciness)
        {
            transform.position = startPosition;
            transform.rotation = Quaternion.identity;
            _isGrounded = false;
            _mudOverlapCount = 0;

            if (_runtimeMaterial != null)
            {
                _runtimeMaterial.bounciness = bounciness;
                _circleCollider.sharedMaterial = _runtimeMaterial;
            }

            _rb.bodyType = RigidbodyType2D.Kinematic;
            _rb.gravityScale = _balance != null ? _balance.BallGravityScale : 3.0f;
            _rb.linearVelocity = Vector2.zero;
            _rb.angularVelocity = 0f;
            _rb.linearDamping = _balance != null ? _balance.AirLinearDamping : 0.04f;
            _rb.angularDamping = 0.05f;

            if (_trail != null)
            {
                _trail.Clear();
                _trail.emitting = false;
            }
        }

        public void Launch(Vector2 velocity, bool isPerfect)
        {
            _isGrounded = false;
            _mudOverlapCount = 0;
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = _balance != null ? _balance.BallGravityScale : 3.0f;
            _rb.linearDamping = _balance != null ? _balance.AirLinearDamping : 0.04f;
            _rb.linearVelocity = velocity;
            _rb.angularVelocity = -velocity.x * 45f;

            if (_trail != null)
            {
                _trail.Clear();
                _trail.emitting = true;
            }

            GameEvents.RaiseBallLaunched(transform.position, isPerfect, velocity.magnitude);
        }

        public void StopBall()
        {
            _rb.linearVelocity = Vector2.zero;
            _rb.angularVelocity = 0f;
            _rb.bodyType = RigidbodyType2D.Kinematic;
            _isGrounded = false;
            _mudOverlapCount = 0;

            if (_trail != null)
            {
                _trail.emitting = false;
            }
        }

        public void ApplyBoost(float speedAdd, float upwardLift)
        {
            if (_rb.bodyType != RigidbodyType2D.Dynamic) return;

            Vector2 vel = _rb.linearVelocity;
            vel.x += speedAdd;
            vel.y = Mathf.Max(vel.y + upwardLift, upwardLift);
            _rb.linearVelocity = vel;
            _rb.angularVelocity = -vel.x * 55f;

            GameEvents.RaiseBoostTriggered(transform.position);
        }

        public void ApplySpringPad(float upwardSpeed, float forwardBoost)
        {
            if (_rb.bodyType != RigidbodyType2D.Dynamic) return;

            Vector2 vel = _rb.linearVelocity;
            vel.x = Mathf.Max(vel.x + forwardBoost, forwardBoost * 1.4f);
            vel.y = Mathf.Max(vel.y, upwardSpeed);
            _rb.linearVelocity = vel;
            _isGrounded = false;

            GameEvents.RaiseSpringPadTriggered(transform.position);
        }

        public void ApplyObstacleSlowdown(float horizontalMultiplier, string label)
        {
            if (_rb.bodyType != RigidbodyType2D.Dynamic) return;

            Vector2 vel = _rb.linearVelocity;
            vel.x *= Mathf.Clamp(horizontalMultiplier, 0.25f, 0.95f);
            _rb.linearVelocity = vel;

            GameEvents.RaiseObstacleHit(transform.position, label);
        }

        public void SetInMud(bool inMud)
        {
            _mudOverlapCount = Mathf.Max(0, _mudOverlapCount + (inMud ? 1 : -1));
            if (_rb.bodyType == RigidbodyType2D.Dynamic && _balance != null)
            {
                _rb.linearDamping = _mudOverlapCount > 0
                    ? _balance.MudLinearDamping
                    : _balance.AirLinearDamping;
            }
        }

        private void FixedUpdate()
        {
            if (_rb.bodyType != RigidbodyType2D.Dynamic || _balance == null) return;

            Vector2 vel = _rb.linearVelocity;

            if (_isGrounded)
            {
                float drag = _balance.GroundedRollingDrag;
                if (Mathf.Abs(vel.x) < _balance.BrakeVelocityThreshold && Mathf.Abs(vel.y) < 1.25f)
                {
                    drag = _balance.BrakeDeceleration;
                }

                vel.x = Mathf.MoveTowards(vel.x, 0f, drag * Time.fixedDeltaTime);
                _rb.linearVelocity = vel;
                _rb.angularVelocity = -vel.x * 65f;
            }
            else
            {
                _rb.angularVelocity = -vel.x * 35f;
            }

            if (_trail != null)
            {
                float speed01 = Mathf.Clamp01(vel.magnitude / 32f);
                _trail.startWidth = Mathf.Lerp(0.28f, 0.72f, speed01);
            }

            _isGrounded = false;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!IsGroundCollider(collision.collider)) return;

            _isGrounded = true;
            float impactSpeed = collision.relativeVelocity.magnitude;
            if (impactSpeed > 1.8f)
            {
                Vector3 point = collision.contactCount > 0
                    ? (Vector3)collision.GetContact(0).point
                    : transform.position;
                GameEvents.RaiseBallBounced(point, impactSpeed);
            }
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (!IsGroundCollider(collision.collider)) return;

            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y > 0.5f)
                {
                    _isGrounded = true;
                    break;
                }
            }
        }

        private static bool IsGroundCollider(Collider2D col)
        {
            if (col == null) return false;
            if (col.TryGetComponent<InfiniteGround>(out _)) return true;
            Transform parent = col.transform.parent;
            return parent != null && parent.TryGetComponent<InfiniteGround>(out _);
        }
    }
}
