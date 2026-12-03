using System.Collections;
using Mossbound.Dialogue;
using Mossbound.Player;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Events;

namespace Mossbound.Level
{
    [RequireComponent(typeof(DialogueRunner))]
    public class TowerIntro : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DialogueData introDialogue;
        [SerializeField] private IntroDragon introDragon;
        [SerializeField] private CinemachineCamera cinemachineCamera;
        [SerializeField] private LavaRise lava;
        [Tooltip("Об'єкт першого чекпоінта (Start). Вимкни його в сцені — скрипт увімкне його сам після інтро.")]
        [SerializeField] private GameObject startCheckpoint;

        [Header("Timings")]
        [SerializeField, Min(0f)] private float startDelay = 0.4f;
        [SerializeField, Min(0f)] private float cameraPanToDragonTime = 1.2f;
        [SerializeField, Min(0f)] private float watchDragonFlyTime = 1.0f;
        [SerializeField, Min(0f)] private float cameraReturnTime = 1.2f;

        [Header("Events")]
        [SerializeField] private UnityEvent onIntroFinished;

        private DialogueRunner dialogueRunner;
        private PlayerController player;
        private Transform originalCameraTarget;
        private GameObject tempFocusPoint;
        private bool dialogueDone;

        private void Awake()
        {
            dialogueRunner = GetComponent<DialogueRunner>();
        }

        private void Start()
        {
            player = FindFirstObjectByType<PlayerController>();
            if (cinemachineCamera == null)
                cinemachineCamera = FindFirstObjectByType<CinemachineCamera>();

            if (startCheckpoint != null)
                startCheckpoint.SetActive(false);

            StartCoroutine(IntroSequence());
        }

        private void OnDestroy()
        {
            if (tempFocusPoint != null)
                Destroy(tempFocusPoint);
        }

        private IEnumerator IntroSequence()
        {
            if (player != null)
            {
                float groundWait = 0f;
                while (!player.Sensor.IsGrounded && groundWait < 0.5f)
                {
                    groundWait += Time.deltaTime;
                    yield return null;
                }

                player.SetFrozen(true);
            }

            if (startDelay > 0f)
                yield return new WaitForSeconds(startDelay);

            Vector3 dragonPos = introDragon != null ? introDragon.transform.position : Vector3.zero;
            if (cinemachineCamera != null && introDragon != null)
            {
                originalCameraTarget = cinemachineCamera.Target.TrackingTarget;
                Vector3 startPos = originalCameraTarget != null ? originalCameraTarget.position : transform.position;

                tempFocusPoint = new GameObject("IntroCameraFocus");
                tempFocusPoint.transform.position = startPos;
                cinemachineCamera.Target.TrackingTarget = tempFocusPoint.transform;

                yield return PanFocusPoint(startPos, dragonPos, cameraPanToDragonTime);
            }

            if (introDialogue != null && player != null)
            {
                dialogueDone = false;
                dialogueRunner.Finished += OnDialogueEnded;
                dialogueRunner.Interrupted += OnDialogueEnded;

                if (dialogueRunner.TryRun(player, dialogueRunner.PlayLines(introDialogue)))
                {
                    yield return new WaitUntil(() => dialogueDone);
                }

                dialogueRunner.Finished -= OnDialogueEnded;
                dialogueRunner.Interrupted -= OnDialogueEnded;

                player.SetFrozen(true);
            }

            if (introDragon != null)
            {
                introDragon.FlyAway();

                if (watchDragonFlyTime > 0f)
                    yield return new WaitForSeconds(watchDragonFlyTime);
            }

            if (cinemachineCamera != null && originalCameraTarget != null && tempFocusPoint != null)
            {
                yield return PanFocusPoint(tempFocusPoint.transform.position, originalCameraTarget.position, cameraReturnTime);
                cinemachineCamera.Target.TrackingTarget = originalCameraTarget;
            }

            if (tempFocusPoint != null)
                Destroy(tempFocusPoint);

            if (player != null)
            {
                player.SetFrozen(false);
                player.Input.ClearBuffers();
            }

            if (startCheckpoint != null)
                startCheckpoint.SetActive(true);

            LavaRise targetLava = lava != null ? lava : LavaRise.Instance;
            if (targetLava != null)
                targetLava.StartRising();

            onIntroFinished.Invoke();
        }

        private IEnumerator PanFocusPoint(Vector3 from, Vector3 to, float duration)
        {
            if (duration <= 0f)
            {
                tempFocusPoint.transform.position = to;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                tempFocusPoint.transform.position = Vector3.Lerp(from, to, t);
                yield return null;
            }

            tempFocusPoint.transform.position = to;
        }

        private void OnDialogueEnded()
        {
            dialogueDone = true;
        }
    }
}