using Mossbound.Player;
using UnityEngine;

namespace Mossbound.Level
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class LavaCheckpoint : MonoBehaviour
    {
        [SerializeField] private LavaRise lava;
        [Tooltip("The lava restarts this far below its current height.")]
        [SerializeField, Min(0f)] private float lavaSafetyMargin = 4f;
        [Tooltip("The lava never restarts closer than this to the checkpoint.")]
        [SerializeField, Min(0f)] private float minGapBelowCheckpoint = 3f;
        [Tooltip("0 = keep the current lava speed.")]
        [SerializeField, Min(0f)] private float speedFromHere;

        private bool isActivated;

        private void Reset()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isActivated)
                return;

            if (other.GetComponentInParent<PlayerRespawn>() == null)
                return;

            LavaRise target = lava != null ? lava : LavaRise.Instance;
            if (target == null)
                return;

            isActivated = true;
            float resetY = Mathf.Min(target.SurfaceY - lavaSafetyMargin, transform.position.y - minGapBelowCheckpoint);
            target.SaveCheckpoint(resetY, speedFromHere);
        }
    }
}