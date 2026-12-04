using System.Collections;
using UnityEngine;

namespace Mossbound.Level
{
    public class IntroDragon : MonoBehaviour
    {
        [Header("Flight Settings")]
        [SerializeField] private Vector2 flyDirection = new Vector2(0.3f, 1f);
        [SerializeField, Min(1f)] private float flySpeed = 9f;
        [SerializeField, Min(0.5f)] private float flyDuration = 2.5f;

        [Header("Visuals")]
        [SerializeField] private Animator animator;
        [SerializeField] private string flyBoolParameter = "IsFlying";

        private bool isFlying;

        private void Awake()
        {
            if (animator == null)
                animator = GetComponentInChildren<Animator>();
        }

        public void FlyAway()
        {
            if (isFlying) return;
            isFlying = true;
            StartCoroutine(FlyRoutine());
        }

        private IEnumerator FlyRoutine()
        {
            if (animator != null && !string.IsNullOrEmpty(flyBoolParameter))
                animator.SetBool(flyBoolParameter, true);

            Vector3 dir = ((Vector3)flyDirection).normalized;
            float timer = 0f;

            while (timer < flyDuration)
            {
                transform.position += dir * (flySpeed * Time.deltaTime);
                timer += Time.deltaTime;
                yield return null;
            }

            gameObject.SetActive(false);
        }
    }
}