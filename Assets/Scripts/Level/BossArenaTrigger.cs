using Mossbound.Player;
using UnityEngine;
using UnityEngine.Events;

namespace Mossbound.Level
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class BossArenaTrigger : MonoBehaviour
    {
        [SerializeField] private BossDoor[] doors;
        [SerializeField] private LavaRise lava;
        [SerializeField] private UnityEvent onFightStarted;
        [SerializeField] private UnityEvent onFightReset;
        [SerializeField] private UnityEvent onFightWon;

        private PlayerRespawn respawn;
        private bool fightActive;
        private bool fightWon;

        private void Reset()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
        }

        private void Start()
        {
            respawn = FindFirstObjectByType<PlayerRespawn>();
            if (respawn != null)
                respawn.Respawned += OnPlayerRespawned;
        }

        private void OnDestroy()
        {
            if (respawn != null)
                respawn.Respawned -= OnPlayerRespawned;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (fightActive || fightWon)
                return;

            if (other.GetComponentInParent<PlayerRespawn>() == null)
                return;

            StartFight();
        }

        private void StartFight()
        {
            fightActive = true;
            SetDoors(true);

            LavaRise target = lava != null ? lava : LavaRise.Instance;
            if (target != null)
                target.Halt();

            onFightStarted.Invoke();
        }

        public void WinFight()
        {
            if (!fightActive)
                return;

            fightActive = false;
            fightWon = true;
            SetDoors(false);
            onFightWon.Invoke();
        }

        private void OnPlayerRespawned()
        {
            if (!fightActive)
                return;

            fightActive = false;
            SetDoors(false);
            onFightReset.Invoke();
        }

        private void SetDoors(bool closed)
        {
            if (doors == null)
                return;

            foreach (BossDoor door in doors)
            {
                if (door == null)
                    continue;

                if (closed)
                    door.Close();
                else
                    door.Open();
            }
        }
    }
}