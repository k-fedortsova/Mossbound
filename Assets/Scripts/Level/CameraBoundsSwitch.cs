using Mossbound.Gameplay;
using Unity.Cinemachine;
using UnityEngine;

namespace Mossbound.Level
{
    public class CameraBoundsSwitch : MonoBehaviour, IResettable
    {
        [Header("References")]
        [SerializeField] private CinemachineConfiner2D confiner;
        [SerializeField] private CinemachineCamera virtualCamera;
        [Tooltip("Polygon Collider 2D арени (Is Trigger, шар Ignore Raycast).")]
        [SerializeField] private Collider2D arenaBounds;

        [Header("Zoom")]
        [Tooltip("0 = не змінювати розмір камери.")]
        [SerializeField, Min(0f)] private float arenaOrthoSize;
        [SerializeField, Min(0.1f)] private float zoomTime = 1.5f;

        private Collider2D defaultBounds;
        private float defaultOrthoSize;
        private float targetOrthoSize;
        private bool arenaActive;
        private bool savedArenaActive;

        private void Awake()
        {
            if (confiner == null)
                confiner = FindFirstObjectByType<CinemachineConfiner2D>();
            if (virtualCamera == null && confiner != null)
                virtualCamera = confiner.GetComponent<CinemachineCamera>();

            if (confiner != null)
                defaultBounds = confiner.BoundingShape2D;
            if (virtualCamera != null)
                defaultOrthoSize = virtualCamera.Lens.OrthographicSize;

            targetOrthoSize = defaultOrthoSize;
            WorldReset.Register(this);
        }

        private void OnDestroy()
        {
            WorldReset.Unregister(this);
        }

        private void Update()
        {
            if (virtualCamera == null)
                return;

            LensSettings lens = virtualCamera.Lens;
            if (Mathf.Approximately(lens.OrthographicSize, targetOrthoSize))
                return;

            float speed = Mathf.Max(0.01f, Mathf.Abs(arenaOrthoSize - defaultOrthoSize)) / zoomTime;
            lens.OrthographicSize = Mathf.MoveTowards(lens.OrthographicSize, targetOrthoSize, speed * Time.deltaTime);
            virtualCamera.Lens = lens;
        }

        public void ApplyArena() => SetArena(true, false);

        public void RestoreDefault() => SetArena(false, false);

        public void SaveState()
        {
            savedArenaActive = arenaActive;
        }

        public void RestoreState()
        {
            SetArena(savedArenaActive, true);
        }

        private void SetArena(bool on, bool snapZoom)
        {
            arenaActive = on;

            Collider2D shape = on ? arenaBounds : defaultBounds;
            if (confiner != null && shape != null)
            {
                confiner.BoundingShape2D = shape;
                confiner.InvalidateBoundingShapeCache();
            }

            targetOrthoSize = on && arenaOrthoSize > 0f ? arenaOrthoSize : defaultOrthoSize;

            if (snapZoom && virtualCamera != null)
            {
                LensSettings lens = virtualCamera.Lens;
                lens.OrthographicSize = targetOrthoSize;
                virtualCamera.Lens = lens;
            }
        }
    }
}