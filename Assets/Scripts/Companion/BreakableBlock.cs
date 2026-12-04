using System.Collections;
using Mossbound.Gameplay;
using Mossbound.Player;
using UnityEngine;

namespace Mossbound.Companion
{
    public class BreakableBlock : CompanionInteractable, IResettable
    {
        [Header("Block Sprites")]
        [SerializeField] private Sprite[] damageSprites;
        [SerializeField] private Sprite debrisSprite;
        [SerializeField, Min(1)] private int debrisCountPerBlock = 6;

        [Header("Juice & Timings")]
        [SerializeField] private float hitDuration = 0.25f;

        private SpriteRenderer[] blockRenderers;
        private Collider2D[] blockColliders;
        private Vector3 startLocalPos;
        private int currentHits;
        private int savedHits;
        private int resetEpoch;
        private bool isBroken;
        private const int MaxHits = 3;

        public override bool CanInteract => base.CanInteract && !isBroken && currentHits < MaxHits;

        private void Awake()
        {
            blockRenderers = GetComponentsInChildren<SpriteRenderer>();
            blockColliders = GetComponentsInChildren<Collider2D>();
            startLocalPos = transform.localPosition;
            UpdateSprites(0);
            WorldReset.Register(this);
        }

        private void OnDestroy()
        {
            WorldReset.Unregister(this);
        }

        public override IEnumerator Interact(PlayerHealth playerHealth)
        {
            int epoch = resetEpoch;
            yield return new WaitForSeconds(hitDuration);

            if (epoch != resetEpoch || isBroken)
                yield break;

            currentHits++;

            if (currentHits >= MaxHits)
            {
                SpawnDebris();
                SetBroken(true);
            }
            else
            {
                UpdateSprites(currentHits);
                StartCoroutine(ShakeRoutine(0.12f, 0.08f));
            }
        }

        public void SaveState()
        {
            savedHits = currentHits;
        }

        public void RestoreState()
        {
            resetEpoch++;
            StopAllCoroutines();
            transform.localPosition = startLocalPos;

            currentHits = savedHits;
            SetBroken(currentHits >= MaxHits);
            UpdateSprites(currentHits);
        }

        private void SetBroken(bool broken)
        {
            isBroken = broken;

            foreach (SpriteRenderer sr in blockRenderers)
                if (sr != null) sr.enabled = !broken;

            foreach (Collider2D col in blockColliders)
                if (col != null) col.enabled = !broken;

            if (broken && CompanionController.Instance != null)
                CompanionController.Instance.UnregisterInteractable(this);
        }

        private void SpawnDebris()
        {
            if (debrisSprite == null) return;

            foreach (SpriteRenderer sr in blockRenderers)
            {
                if (sr != null)
                {
                    DebrisPiece.SpawnBurst(
                        sr.transform.position,
                        debrisSprite,
                        debrisCountPerBlock,
                        sr.sortingLayerID,
                        sr.sortingOrder);
                }
            }
        }

        private void UpdateSprites(int spriteIndex)
        {
            if (damageSprites == null || spriteIndex >= damageSprites.Length) return;

            foreach (SpriteRenderer sr in blockRenderers)
            {
                if (sr != null)
                    sr.sprite = damageSprites[spriteIndex];
            }
        }

        private IEnumerator ShakeRoutine(float duration, float magnitude)
        {
            float elapsed = 0f;

            while (elapsed < duration)
            {
                float x = Random.Range(-1f, 1f) * magnitude;
                float y = Random.Range(-1f, 1f) * magnitude;
                transform.localPosition = startLocalPos + new Vector3(x, y, 0f);
                elapsed += Time.deltaTime;
                yield return null;
            }

            transform.localPosition = startLocalPos;
        }
    }
}