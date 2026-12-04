using Mossbound.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Mossbound.UI
{
    public class GoldCounter : MonoBehaviour
    {
        private const string StylePath = "GoldCounterStyle";
        private static readonly Vector2 Position = new Vector2(-16f, -165f);
        private const float IconSize = 52f;
        private const float IconCenterX = -96f;
        private const float FadeSpeed = 4f;
        private const float PopScale = 1.35f;
        private const float PopTime = 0.25f;

        private CanvasGroup group;
        private RectTransform popTarget;
        private Text amount;
        private CanvasGroup banner;
        private float targetAlpha;
        private float shownAlpha;
        private float popTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            var hud = FindAnyObjectByType<LevelHud>();
            if (hud == null || hud.GetComponentInChildren<GoldCounter>(true) != null)
                return;

            var go = new GameObject("Gold Counter", typeof(RectTransform));
            go.layer = hud.gameObject.layer;
            go.transform.SetParent(hud.transform, false);
            Transform fade = hud.transform.Find("Screen Fade");
            if (fade != null)
                go.transform.SetSiblingIndex(fade.GetSiblingIndex());
            go.AddComponent<GoldCounter>().Build(hud.transform);
        }

        private void Build(Transform hud)
        {
            var rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = Position;
            rect.sizeDelta = new Vector2(130f, 64f);
            banner = hud.Find("Banner")?.GetComponent<CanvasGroup>();

            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            var coin = new GameObject("Coin", typeof(RectTransform), typeof(Image));
            coin.layer = gameObject.layer;
            coin.transform.SetParent(transform, false);
            popTarget = (RectTransform)coin.transform;
            popTarget.anchorMin = popTarget.anchorMax = new Vector2(1f, 0.5f);
            popTarget.pivot = new Vector2(0.5f, 0.5f);
            popTarget.anchoredPosition = new Vector2(IconCenterX, 0f);
            popTarget.sizeDelta = new Vector2(IconSize, IconSize);
            var icon = coin.GetComponent<Image>();
            icon.raycastTarget = false;
            icon.preserveAspect = true;
            var style = Resources.Load<GoldCounterStyle>(StylePath);
            if (style != null && style.Icon != null)
                icon.sprite = CropIcon(style);
            else
                icon.color = new Color(1f, 0.82f, 0.3f);

            var label = new GameObject("Amount", typeof(RectTransform), typeof(Text), typeof(Outline));
            label.layer = gameObject.layer;
            label.transform.SetParent(transform, false);
            var labelRect = (RectTransform)label.transform;
            labelRect.anchorMin = labelRect.anchorMax = new Vector2(1f, 0.5f);
            labelRect.pivot = new Vector2(0f, 0.5f);
            labelRect.anchoredPosition = new Vector2(IconCenterX + IconSize * 0.5f + 8f, 0f);
            labelRect.sizeDelta = new Vector2(80f, 60f);

            amount = label.GetComponent<Text>();
            amount.alignment = TextAnchor.MiddleLeft;
            amount.horizontalOverflow = HorizontalWrapMode.Overflow;
            amount.raycastTarget = false;
            Text timer = hud.Find("Timer")?.GetComponent<Text>();
            amount.font = timer != null ? timer.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            amount.fontSize = timer != null ? timer.fontSize : 34;
            amount.color = new Color(1f, 0.86f, 0.45f);
            var outline = label.GetComponent<Outline>();
            outline.effectColor = new Color(0.1f, 0.08f, 0.15f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);

            Refresh(PlayerGold.TotalGold, pop: false);
            shownAlpha = targetAlpha;
            group.alpha = shownAlpha;
        }

        private static Sprite CropIcon(GoldCounterStyle style)
        {
            Sprite source = style.Icon;
            Rect crop = style.IconCrop;
            if (crop.width <= 0f || crop.height <= 0f)
                return source;

            var area = new Rect(source.rect.position + crop.position, crop.size);
            var bounds = new Rect(0f, 0f, source.texture.width, source.texture.height);
            if (!bounds.Contains(area.min) || !bounds.Contains(area.max - Vector2.one * 0.001f))
            {
                Debug.LogWarning($"{nameof(GoldCounter)}: icon crop {crop} is outside the sprite; showing the whole sprite.");
                return source;
            }
            return Sprite.Create(source.texture, area, new Vector2(0.5f, 0.5f), source.pixelsPerUnit);
        }

        private void OnEnable() => PlayerGold.GoldChanged += OnGoldChanged;
        private void OnDisable() => PlayerGold.GoldChanged -= OnGoldChanged;

        private void OnGoldChanged(int total) => Refresh(total, pop: true);

        private void Refresh(int total, bool pop)
        {
            if (amount == null)
                return;

            amount.text = total.ToString();
            targetAlpha = total > 0 ? 1f : 0f;
            if (pop && total > 0)
                popTimer = PopTime;
        }

        private void Update()
        {
            shownAlpha = Mathf.MoveTowards(shownAlpha, targetAlpha, FadeSpeed * Time.unscaledDeltaTime);
            float bannerAlpha = banner != null ? banner.alpha : 0f;
            group.alpha = shownAlpha * (1f - bannerAlpha);

            if (popTimer > 0f)
            {
                popTimer = Mathf.Max(0f, popTimer - Time.unscaledDeltaTime);
                float t = popTimer / PopTime;
                popTarget.localScale = Vector3.one * Mathf.Lerp(1f, PopScale, t * t);
            }
        }
    }
}
