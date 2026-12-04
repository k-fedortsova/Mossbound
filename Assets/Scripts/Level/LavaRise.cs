using Mossbound.Player;
using UnityEngine;

namespace Mossbound.Level
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class LavaRise : MonoBehaviour
    {
        [SerializeField] private bool startOnPlay;
        [SerializeField, Min(0f)] private float riseSpeed = 0.6f;
        [SerializeField] private float maxSurfaceY = 100f;
        [Tooltip("Seconds the lava waits after the player respawns.")]
        [SerializeField, Min(0f)] private float respawnHoldTime = 2.5f;

        private Rigidbody2D body;
        private PlayerRespawn respawn;
        private bool isRising;
        private bool isHalted;
        private float holdTimer;
        private float checkpointY;
        private float checkpointSpeed;

        public static LavaRise Instance { get; private set; }
        public float SurfaceY => body != null ? body.position.y : transform.position.y;
        public bool IsHalted => isHalted;

        private void Reset()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
        }

        private void Awake()
        {
            Instance = this;
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            checkpointY = body.position.y;
            checkpointSpeed = riseSpeed;
        }

        private void Start()
        {
            respawn = FindFirstObjectByType<PlayerRespawn>();
            if (respawn != null)
                respawn.Respawned += OnPlayerRespawned;

            if (startOnPlay)
                StartRising();
        }

        private void OnDestroy()
        {
            if (respawn != null)
                respawn.Respawned -= OnPlayerRespawned;
            if (Instance == this)
                Instance = null;
        }

        private void FixedUpdate()
        {
            if (!isRising || isHalted)
                return;

            if (holdTimer > 0f)
            {
                holdTimer -= Time.fixedDeltaTime;
                return;
            }

            float nextY = Mathf.Min(body.position.y + riseSpeed * Time.fixedDeltaTime, maxSurfaceY);
            body.MovePosition(new Vector2(body.position.x, nextY));
        }

        public void StartRising()
        {
            isRising = true;
        }

        public void Halt()
        {
            isHalted = true;
        }

        public void Resume()
        {
            isHalted = false;
            if (isRising)
                ResetToCheckpoint();
        }

        public void SetSpeed(float speed)
        {
            riseSpeed = Mathf.Max(0f, speed);
        }

        public void SaveCheckpoint(float resetSurfaceY, float speedFromHere)
        {
            checkpointY = Mathf.Max(checkpointY, resetSurfaceY);

            if (speedFromHere > 0f)
            {
                riseSpeed = speedFromHere;
                checkpointSpeed = speedFromHere;
            }
        }

        private void OnPlayerRespawned()
        {
            if (!isRising || isHalted)
                return;

            ResetToCheckpoint();
        }

        private void ResetToCheckpoint()
        {
            Vector2 resetPosition = new Vector2(body.position.x, checkpointY);
            body.position = resetPosition;
            transform.position = new Vector3(resetPosition.x, resetPosition.y, transform.position.z);
            riseSpeed = checkpointSpeed;
            holdTimer = respawnHoldTime;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.4f, 0f, 0.9f);
            Vector3 p = transform.position;
            Gizmos.DrawLine(p + Vector3.left * 15f, p + Vector3.right * 15f);
        }
    }
}