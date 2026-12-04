using UnityEngine;

namespace Mossbound.Enemies
{
    [RequireComponent(typeof(EnemyHealth))]
    public class EnemyLoot : MonoBehaviour
    {
        private const float MaxFloorDistance = 6f;

        [SerializeField] private GameObject lootPrefab;
        [Tooltip("From the floor under the enemy (or from its pivot if no floor is found), so the pickup lies on the ground.")]
        [SerializeField] private Vector2 spawnOffset = new Vector2(0f, 0.5f);
        [Tooltip("Empty: Ground and Wall.")]
        [SerializeField] private LayerMask floorLayers;

        private EnemyHealth health;

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            Require.Assigned(lootPrefab, nameof(lootPrefab), this);
        }

        private void OnEnable() => health.Died += Drop;
        private void OnDisable() => health.Died -= Drop;

        private void Drop()
        {
            if (lootPrefab == null)
                return;

            Vector2 origin = transform.position;
            int mask = floorLayers.value != 0 ? floorLayers.value : LayerMask.GetMask("Ground", "Wall");
            RaycastHit2D floor = Physics2D.Raycast(origin, Vector2.down, MaxFloorDistance, mask);
            Vector2 basePoint = floor.collider != null ? new Vector2(origin.x, floor.point.y) : origin;
            Instantiate(lootPrefab, basePoint + spawnOffset, Quaternion.identity);
        }
    }
}
