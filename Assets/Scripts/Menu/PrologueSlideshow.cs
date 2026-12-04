using System;
using System.Collections;
using Mossbound.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Mossbound.Menu
{
    // Story slides before the first level: a picture, a ribbon title and a short caption.
    // Continue reveals the whole caption or moves to the next slide; Skip jumps to the level.
    public class PrologueSlideshow : MonoBehaviour
    {
        [Serializable]
        public struct Slide
        {
            public Sprite image;
            public string title;
            [TextArea(2, 4)] public string caption;
        }

        [SerializeField] private Slide[] slides;

        [Header("Scene")]
        [Tooltip("Two full-screen images under the same parent, below the banner; they are cross-faded between slides.")]
        [SerializeField] private Image backImage;
        [SerializeField] private Image frontImage;
        [SerializeField] private CanvasGroup banner;
        [SerializeField] private Text titleText;
        [SerializeField] private Text captionText;
        [SerializeField] private CanvasGroup continueHint;
        [SerializeField] private ScreenFader fader;

        [Header("Input")]
        [SerializeField] private InputActionReference continueAction;
        [SerializeField] private InputActionReference skipAction;

        [Header("Timing")]
        [SerializeField, Min(0.01f)] private float crossfadeTime = 1.4f;
        [SerializeField, Min(0.01f)] private float bannerFadeTime = 0.45f;
        [SerializeField, Min(1f)] private float charactersPerSecond = 40f;
        [Tooltip("How much each picture slowly grows while it is on screen.")]
        [SerializeField, Min(0f)] private float driftZoom = 0.06f;
        [SerializeField, Min(0.1f)] private float driftTime = 14f;
        [SerializeField, Min(0.01f)] private float exitFadeTime = 1.2f;

        private Image shownImage;
        private float shownSince;
        private bool leaving;

        private void Awake()
        {
            Require.NotEmpty(slides, nameof(slides), this);
            Require.Assigned(backImage, nameof(backImage), this);
            Require.Assigned(frontImage, nameof(frontImage), this);
            Require.Assigned(banner, nameof(banner), this);
            Require.Assigned(titleText, nameof(titleText), this);
            Require.Assigned(captionText, nameof(captionText), this);
            Require.Assigned(continueAction, nameof(continueAction), this);

            banner.alpha = 0f;
            if (continueHint != null)
                continueHint.alpha = 0f;
            SetAlpha(backImage, 0f);
            SetAlpha(frontImage, 0f);
        }

        private void OnEnable()
        {
            continueAction.action.Enable();
            skipAction?.action.Enable();
        }

        private void OnDisable()
        {
            continueAction.action.Disable();
            skipAction?.action.Disable();
        }

        private void Start() => StartCoroutine(Play());

        private void Update()
        {
            if (shownImage != null)
            {
                float t = Mathf.Clamp01((Time.time - shownSince) / driftTime);
                shownImage.rectTransform.localScale = Vector3.one * (1f + driftZoom * Mathf.SmoothStep(0f, 1f, t));
            }

            if (!leaving && skipAction != null && skipAction.action.WasPressedThisFrame())
                StartCoroutine(Leave());
        }

        private IEnumerator Play()
        {
            for (int i = 0; i < slides.Length && !leaving; i++)
            {
                if (i > 0)
                    yield return Fade(banner, 0f, bannerFadeTime);
                yield return ShowImage(slides[i].image);

                titleText.text = slides[i].title;
                captionText.text = string.Empty;
                yield return Fade(banner, 1f, bannerFadeTime);
                yield return TypeCaption(slides[i].caption);
                yield return WaitForContinue();
            }

            if (!leaving)
                yield return Leave();
        }

        private IEnumerator ShowImage(Sprite sprite)
        {
            Image next = shownImage == frontImage ? backImage : frontImage;
            Image previous = shownImage;
            next.sprite = sprite;
            next.rectTransform.localScale = Vector3.one;
            next.transform.SetAsLastSibling();
            SetAlpha(next, 0f);

            shownImage = next;
            shownSince = Time.time;

            for (float time = 0f; time < crossfadeTime; time += Time.deltaTime)
            {
                SetAlpha(next, Mathf.SmoothStep(0f, 1f, time / crossfadeTime));
                yield return null;
            }
            SetAlpha(next, 1f);
            if (previous != null)
                SetAlpha(previous, 0f);
        }

        private IEnumerator TypeCaption(string caption)
        {
            float shown = 0f;
            while (shown < caption.Length)
            {
                if (leaving)
                    yield break;
                if (continueAction.action.WasPressedThisFrame())
                    break;
                shown += charactersPerSecond * Time.deltaTime;
                captionText.text = caption.Substring(0, Mathf.Min(caption.Length, (int)shown));
                yield return null;
            }
            captionText.text = caption;
            yield return null;
        }

        private IEnumerator WaitForContinue()
        {
            while (!leaving && !continueAction.action.WasPressedThisFrame())
            {
                if (continueHint != null)
                    continueHint.alpha = 0.55f + 0.45f * Mathf.Sin(Time.time * 3f);
                yield return null;
            }
            if (continueHint != null)
                continueHint.alpha = 0f;
        }

        private IEnumerator Leave()
        {
            if (leaving)
                yield break;
            leaving = true;
            if (continueHint != null)
                continueHint.alpha = 0f;

            if (fader != null)
                yield return fader.Fade(1f, exitFadeTime);

            ScreenFader.FadeInOnNextLoad();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
        }

        private static IEnumerator Fade(CanvasGroup group, float target, float duration)
        {
            float start = group.alpha;
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                group.alpha = Mathf.Lerp(start, target, time / duration);
                yield return null;
            }
            group.alpha = target;
        }

        private static void SetAlpha(Image image, float alpha)
        {
            Color color = image.color;
            color.a = alpha;
            image.color = color;
        }
    }
}
