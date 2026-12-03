using UnityEngine;

namespace Mossbound.Enemies
{
    [RequireComponent(typeof(EnemyHealth))]
    public class EnemyLoot : MonoBehaviour
    {
        [SerializeField] private GameObject lootPrefab;
        [Tooltip("From the enemy's pivot, so the pickup floats in the air instead of sinking into the ground.")]
        [SerializeField] private Vector2 spawnOffset = new Vector2(0f, 0.5f);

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
            if (lootPrefab != null)
                Instantiate(lootPrefab, transform.position + (Vector3)spawnOffset, Quaternion.identity);
        }
    }
}
