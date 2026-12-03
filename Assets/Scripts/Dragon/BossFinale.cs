using System.Collections;
using Mossbound.Dialogue;
using Mossbound.Enemies;
using Mossbound.Player;
using Mossbound.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace Mossbound.Level
{
    [RequireComponent(typeof(DialogueRunner))]
    public class BossFinale : MonoBehaviour
    {
        [SerializeField] private BossDragon boss;

        [Header("Діалоги (можна лишити порожніми)")]
        [SerializeField] private DialogueData beforeChoice;
        [SerializeField] private DialogueData afterSpare;
        [SerializeField] private DialogueData afterSpareNormal;
        [SerializeField] private DialogueData afterKill;

        [Header("Вибір")]
        [SerializeField] private string choiceSpeaker = "Вибір";
        [SerializeField] private string question = "Що зробити з драконом?";
        [SerializeField] private string spareLabel = "Помилувати";
        [SerializeField] private string killLabel = "Добити";

        [Header("Умова хорошої кінцівки")]
        [SerializeField, Min(0)] private int requiredGoldForGoodEnding = 100;

        [Header("Кінцівки (сцени мають бути в Build Settings)")]
        [SerializeField] private string goodEndingScene = "GoodEnding";
        [SerializeField] private string normalEndingScene = "NormalEnding";
        [SerializeField] private string badEndingScene = "BadEnding";
        [SerializeField, Min(0.01f)] private float fadeTime = 1f;
        [SerializeField, Min(0f)] private float sparePause = 2f;
        [SerializeField, Min(0f)] private float killPause = 2.5f;

        [Header("Hooks")]
        [SerializeField] private UnityEvent onSpared;
        [SerializeField] private UnityEvent onSparedNormal;
        [SerializeField] private UnityEvent onKilled;

        private DialogueRunner dialogueRunner;
        private PlayerController controller;
        private int choice = -1;
        private bool awaitingResolve;

        public static bool BossWasSpared { get; private set; }
        public static bool GotGoodEnding { get; private set; }

        private bool HasEnoughGold => PlayerGold.TotalGold >= requiredGoldForGoodEnding;

        private void Awake()
        {
            dialogueRunner = GetComponent<DialogueRunner>();
        }

        private void Start()
        {
            if (boss != null)
                boss.Surrendered += OnBossSurrendered;

            dialogueRunner.Finished += OnDialogueFinished;
        }

        private void OnDestroy()
        {
            if (boss != null)
                boss.Surrendered -= OnBossSurrendered;

            if (dialogueRunner != null)
                dialogueRunner.Finished -= OnDialogueFinished;
        }

        private void OnBossSurrendered()
        {
            choice = -1;
            controller = FindFirstObjectByType<PlayerController>();

            if (controller != null && dialogueRunner.TryRun(controller, FinaleScript()))
            {
                awaitingResolve = true;
                return;
            }

            Debug.LogError($"{nameof(BossFinale)}: не вдалося запустити діалог (немає DialogueBox у сцені?). Дракона помиловано за замовчуванням.", this);
            StartCoroutine(Resolve(true));
        }

        private IEnumerator FinaleScript()
        {
            yield return dialogueRunner.PlayLines(beforeChoice);

            yield return dialogueRunner.Ask(
                choiceSpeaker,
                question,
                new[] { spareLabel, killLabel },
                picked => choice = picked);

            while (choice < 0)
                yield return null;

            DialogueData postChoiceDialogue = choice == 0
                ? (HasEnoughGold ? afterSpare : afterSpareNormal)
                : afterKill;

            yield return dialogueRunner.PlayLines(postChoiceDialogue);
        }

        private void OnDialogueFinished()
        {
            if (!awaitingResolve)
                return;

            awaitingResolve = false;
            StartCoroutine(Resolve(choice == 0));
        }

        private IEnumerator Resolve(bool spared)
        {
            BossWasSpared = spared;
            GotGoodEnding = false;

            if (controller != null)
                controller.SetFrozen(true);

            if (spared)
            {
                if (HasEnoughGold)
                {
                    GotGoodEnding = true;
                    onSpared.Invoke();
                    if (boss != null)
                        boss.Spare();

                    yield return new WaitForSeconds(sparePause);
                    yield return LoadEnding(goodEndingScene);
                }
                else
                {
                    onSparedNormal.Invoke();

                    yield return new WaitForSeconds(sparePause);
                    yield return LoadEnding(normalEndingScene);
                }
            }
            else
            {
                onKilled.Invoke();
                if (boss != null)
                    boss.Kill();

                yield return new WaitForSeconds(killPause);
                yield return LoadEnding(badEndingScene);
            }
        }

        private IEnumerator LoadEnding(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogWarning($"{nameof(BossFinale)}: сцени '{sceneName}' ще нема в Build Settings. Кінцівка буде, коли її додадуть.", this);
                if (controller != null)
                    controller.SetFrozen(false);
                yield break;
            }

            ScreenFader fader = FindAnyObjectByType<ScreenFader>();
            if (fader != null)
                yield return fader.Fade(1f, fadeTime);

            ScreenFader.FadeInOnNextLoad();
            SceneManager.LoadScene(sceneName);
        }
    }
}