using System.Collections;
using Mossbound.Gameplay;
using Mossbound.Player;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Mossbound.Level
{
    [RequireComponent(typeof(Collider2D))]
    public class SecretReveal : MonoBehaviour
    {
        [SerializeField] private Tilemap cover;
        [SerializeField, Min(0.05f)] private float fadeTime = 0.6f;

        [Header("Message")]
        [SerializeField] private string title = "A HIDDEN PASSAGE";
        [SerializeField, TextArea] private string hint = "";

        private bool revealed;

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            Require.Assigned(cover, nameof(cover), this);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (revealed || other.GetComponentInParent<PlayerRespawn>() == null)
                return;

            revealed = true;
            if (!string.IsNullOrEmpty(title) && GameSession.Instance != null)
                GameSession.Instance.ShowMessage(title, hint);
            if (cover != null)
                StartCoroutine(Fade());
        }

        private IEnumerator Fade()
        {
            Color color = cover.color;
            float start = color.a;
            for (float t = 0f; t < fadeTime; t += Time.deltaTime)
            {
                color.a = Mathf.Lerp(start, 0f, t / fadeTime);
                cover.color = color;
                yield return null;
            }
            cover.gameObject.SetActive(false);
        }
    }
}
