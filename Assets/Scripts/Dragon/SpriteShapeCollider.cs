using System.Collections.Generic;
using UnityEngine;

namespace Mossbound.Enemies
{
    [RequireComponent(typeof(PolygonCollider2D))]
    public class SpriteShapeCollider : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;

        private readonly List<Vector2> points = new List<Vector2>();
        private PolygonCollider2D polygon;
        private Sprite lastSprite;
        private bool lastFlipX;

        private void Awake()
        {
            polygon = GetComponent<PolygonCollider2D>();

            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        private void OnEnable()
        {
            lastSprite = null;
        }

        private void LateUpdate()
        {
            if (spriteRenderer == null)
                return;

            if (spriteRenderer.sprite == lastSprite && spriteRenderer.flipX == lastFlipX)
                return;

            Rebuild();
        }

        private void Rebuild()
        {
            Sprite sprite = spriteRenderer.sprite;
            lastSprite = sprite;
            lastFlipX = spriteRenderer.flipX;

            if (sprite == null)
                return;

            int shapeCount = sprite.GetPhysicsShapeCount();
            if (shapeCount == 0)
                return;

            polygon.pathCount = shapeCount;

            for (int i = 0; i < shapeCount; i++)
            {
                points.Clear();
                sprite.GetPhysicsShape(i, points);

                for (int k = 0; k < points.Count; k++)
                {
                    Vector2 point = points[k];
                    if (lastFlipX)
                        point.x = -point.x;

                    Vector3 world = spriteRenderer.transform.TransformPoint(point);
                    points[k] = polygon.transform.InverseTransformPoint(world);
                }

                polygon.SetPath(i, points);
            }
        }
    }
}