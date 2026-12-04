using System.Collections;
using UnityEngine;

namespace Mossbound.Level
{
    public class BossDoor : MonoBehaviour
    {
        [SerializeField] private Vector2 openOffset = new Vector2(0f, 3f);
        [SerializeField, Min(0.1f)] private float slideSpeed = 8f;
        [SerializeField] private bool startOpen = true;

        private Vector3 closedPosition;
        private Vector3 openPosition;
        private Coroutine slideRoutine;

        public bool IsClosed { get; private set; }

        private void Awake()
        {
            closedPosition = transform.localPosition;
            openPosition = closedPosition + (Vector3)openOffset;
            transform.localPosition = startOpen ? openPosition : closedPosition;
            IsClosed = !startOpen;
        }

        public void Close()
        {
            SlideTo(closedPosition, true);
        }

        public void Open()
        {
            SlideTo(openPosition, false);
        }

        private void SlideTo(Vector3 target, bool closed)
        {
            IsClosed = closed;
            if (slideRoutine != null)
                StopCoroutine(slideRoutine);
            slideRoutine = StartCoroutine(SlideRoutine(target));
        }

        private IEnumerator SlideRoutine(Vector3 target)
        {
            while ((transform.localPosition - target).sqrMagnitude > 0.0001f)
            {
                transform.localPosition = Vector3.MoveTowards(transform.localPosition, target, slideSpeed * Time.deltaTime);
                yield return null;
            }

            transform.localPosition = target;
            slideRoutine = null;
        }

        private void OnDrawGizmosSelected()
        {
            if (Application.isPlaying)
                return;

            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position, transform.TransformPoint(openOffset));
        }
    }
}