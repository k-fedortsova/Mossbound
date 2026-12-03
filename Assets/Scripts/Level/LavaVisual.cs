using UnityEngine;

namespace Mossbound.Level
{
    [ExecuteAlways]
    public class LavaVisual : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer surface;
        [SerializeField] private SpriteRenderer fill;
        [SerializeField, Min(1f)] private float width = 40f;
        [SerializeField, Min(0.5f)] private float fillDepth = 30f;

        private void LateUpdate()
        {
            if (surface != null && surface.sprite != null)
                surface.size = new Vector2(width, surface.sprite.bounds.size.y);

            if (fill != null && fill.sprite != null)
                fill.size = new Vector2(width, fillDepth);
        }
    }
}