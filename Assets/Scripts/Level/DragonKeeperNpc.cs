using System.Collections;
using Mossbound.Companion;
using Mossbound.Dialogue;
using Mossbound.Gameplay;
using Mossbound.Player;
using UnityEngine;

namespace Mossbound.Level
{
    [RequireComponent(typeof(NpcInteractionZone), typeof(DialogueRunner))]
    public class DragonKeeperNpc : MonoBehaviour
    {
        private const string Keeper = "Old Mushroom";

        [SerializeField] private CompanionController dragon;
        [SerializeField, Min(1)] private int price = 10;

        [Header("Conversation")]
        [Tooltip("Backstory and how to use the dragon. Played on the first talk only.")]
        [SerializeField] private DialogueData story;
        [SerializeField] private string speaker = Keeper;
        [SerializeField] private DialogueLine welcomeBack = new(Keeper, "Back again? The little one has been watching the path for you.");
        [SerializeField] private DialogueLine noGoldReply = new(Keeper,
            "One gold coin, that's all I ask. The golems in the hollow behind you hoard them. Come back when you have one.");
        [Tooltip("{0} is replaced with the price.")]
        [SerializeField, TextArea(2, 4)] private string offer = "Will you give me {0} gold and take the little one with you?";
        [SerializeField] private string acceptChoice = "Give {0} gold";
        [SerializeField] private string declineChoice = "Not yet";
        [SerializeField] private DialogueLine acceptedReply = new(Keeper, "Then go, both of you. Keep each other safe.");
        [SerializeField] private DialogueLine declinedReply = new(Keeper, "Take your time. We are not going anywhere.");
        [SerializeField] private DialogueLine afterHandOver = new(Keeper, "Treat that dragon well, traveller.");

        [Header("Result")]
        [SerializeField] private string joinedTitle = "A NEW COMPANION";
        [SerializeField, TextArea] private string joinedHint = "Press E near cracked walls, jars and stuck platforms - the dragon will handle them.";

        private NpcInteractionZone zone;
        private DialogueRunner runner;
        private bool storyTold;
        private bool paid;
        private bool handedOver;

        private void Awake()
        {
            zone = GetComponent<NpcInteractionZone>();
            runner = GetComponent<DialogueRunner>();

            Require.Assigned(dragon, nameof(dragon), this);
            Require.Assigned(story, nameof(story), this);

            if (CompanionProgress.HasDragon)
                paid = handedOver = storyTold = true;
        }

        private void OnEnable()
        {
            zone.Interactable = true;
            zone.Interacted += OnInteracted;
            runner.Finished += OnConversationEnded;
            runner.Interrupted += OnConversationEnded;
        }

        private void OnDisable()
        {
            runner.Interrupt();

            zone.Interacted -= OnInteracted;
            runner.Finished -= OnConversationEnded;
            runner.Interrupted -= OnConversationEnded;
        }

        private void OnInteracted(PlayerController player)
        {
            if (runner.TryRun(player, Converse()))
                zone.Interactable = false;
        }

        private IEnumerator Converse()
        {
            if (paid)
            {
                yield return runner.Say(afterHandOver);
                yield break;
            }

            if (!storyTold)
            {
                yield return runner.PlayLines(story);
                storyTold = true;
            }
            else
            {
                yield return runner.Say(welcomeBack);
            }

            if (PlayerGold.TotalGold < price)
            {
                yield return runner.Say(noGoldReply);
                yield break;
            }

            int choice = -1;
            string[] choices = { string.Format(acceptChoice, price), declineChoice };
            yield return runner.Ask(speaker, string.Format(offer, price), choices, picked => choice = picked);

            if (choice == 0 && PlayerGold.TrySpend(price))
            {
                paid = true;
                yield return runner.Say(acceptedReply);
            }
            else
            {
                yield return runner.Say(declinedReply);
            }
        }

        private void OnConversationEnded()
        {
            zone.Interactable = true;

            if (!paid || handedOver || dragon == null)
                return;

            handedOver = true;
            dragon.JoinPlayer();
            if (GameSession.Instance != null)
                GameSession.Instance.ShowMessage(joinedTitle, joinedHint);
        }
    }
}
