using System.Collections;
using Mossbound.Gameplay;
using Mossbound.Player;
using UnityEngine;

namespace Mossbound.Companion
{
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(Rigidbody2D))]
    public class MovableObstacle : CompanionInteractable, IResettable
    {
        [Header("Movement Settings")]
        [SerializeField] private Transform pointA;
        [SerializeField] private Transform pointB;
        [SerializeField, Min(0.1f)] private float moveSpeed = 3.5f;

        private Rigidbody2D rb;
        private Collider2D solidCollider;
        private PlayerCollisionSensor playerSensor;
        private Rigidbody2D riderBody;
        private Rigidbody2D appliedRider;
        private Vector2 appliedVelocity;

        private Vector2 posA;
        private Vector2 posB;
        private Vector2 targetPos;
        private bool isAtB;
        private bool isMoving;
        private bool savedAtB;

        public Vector2 CurrentVelocity { get; private set; }

        public override bool CanInteract => base.CanInteract && !isMoving;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            foreach (Collider2D col in GetComponents<Collider2D>())
            {
                if (!col.isTrigger)
                {
                    solidCollider = col;
                    break;
                }
            }

            posA = pointA != null ? (Vector2)pointA.position : rb.position;
            posB = pointB != null ? (Vector2)pointB.position : rb.position + Vector2.up * 3f;

            WorldReset.Register(this);
        }

        private void OnEnable()
        {
            StartCoroutine(RemoveCarryAfterPhysics());
        }

        protected override void OnDisable()
        {
            RemoveCarry();
            base.OnDisable();
        }

        private void OnDestroy()
        {
            WorldReset.Unregister(this);
        }

        public override IEnumerator Interact(PlayerHealth playerHealth)
        {
            targetPos = isAtB ? posA : posB;
            isMoving = true;

            yield return new WaitUntil(() => !isMoving);
        }

        public void SaveState()
        {
            savedAtB = isMoving ? !isAtB : isAtB;
        }

        public void RestoreState()
        {
            RemoveCarry();
            isMoving = false;
            isAtB = savedAtB;
            CurrentVelocity = Vector2.zero;

            Vector2 pos = isAtB ? posB : posA;
            rb.linearVelocity = Vector2.zero;
            rb.position = pos;
            transform.position = pos;
        }

        private void FixedUpdate()
        {
            if (!isMoving)
            {
                CurrentVelocity = Vector2.zero;
                return;
            }

            Vector2 currentPos = rb.position;
            Vector2 nextPos = Vector2.MoveTowards(currentPos, targetPos, moveSpeed * Time.fixedDeltaTime);

            bool arrived = Vector2.Distance(nextPos, targetPos) <= 0.01f;
            if (arrived)
                nextPos = targetPos;

            Vector2 velocity = (nextPos - currentPos) / Time.fixedDeltaTime;
            CurrentVelocity = velocity;

            rb.MovePosition(nextPos);
            ApplyCarry(velocity);

            if (arrived)
            {
                isAtB = !isAtB;
                isMoving = false;
            }
        }

        private void ApplyCarry(Vector2 velocity)
        {
            if (velocity == Vector2.zero || solidCollider == null)
                return;

            if (playerSensor == null)
                playerSensor = FindFirstObjectByType<PlayerCollisionSensor>();

            if (playerSensor == null || !playerSensor.IsGrounded || playerSensor.GroundCollider != solidCollider)
                return;

            if (riderBody == null)
                riderBody = playerSensor.GetComponentInParent<Rigidbody2D>();
            if (riderBody == null)
                return;

            riderBody.linearVelocity += velocity;
            appliedRider = riderBody;
            appliedVelocity = velocity;
        }

        private IEnumerator RemoveCarryAfterPhysics()
        {
            WaitForFixedUpdate wait = new WaitForFixedUpdate();
            while (true)
            {
                yield return wait;
                RemoveCarry();
            }
        }

        private void RemoveCarry()
        {
            if (appliedRider != null)
                appliedRider.linearVelocity -= appliedVelocity;

            appliedRider = null;
            appliedVelocity = Vector2.zero;
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 a = Application.isPlaying ? (Vector3)posA : (pointA != null ? pointA.position : transform.position);
            Vector3 b = Application.isPlaying ? (Vector3)posB : (pointB != null ? pointB.position : transform.position + Vector3.up * 3f);

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(a, b);
            Gizmos.DrawWireSphere(a, 0.15f);
            Gizmos.DrawWireSphere(b, 0.15f);
        }
    }
}