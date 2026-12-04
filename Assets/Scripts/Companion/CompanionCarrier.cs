using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mossbound.Companion
{
    public static class CompanionProgress
    {
        public static bool HasDragon { get; private set; }

        public static void Unlock() => HasDragon = true;
        public static void Reset() => HasDragon = false;
    }

    public static class CompanionCarrier
    {
        private const string PrefabPath = "DragonCompanion";
        private static readonly Vector3 SpawnOffset = new Vector3(-0.8f, 0.9f, 0f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install()
        {
            CompanionProgress.Reset();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!CompanionProgress.HasDragon)
                return;

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
                return;

            var dragon = Object.FindFirstObjectByType<CompanionController>();
            bool spawned = dragon == null;
            if (spawned)
            {
                var prefab = Resources.Load<GameObject>(PrefabPath);
                if (prefab == null)
                {
                    Debug.LogWarning($"{nameof(CompanionCarrier)}: no Resources/{PrefabPath} prefab; the dragon can't follow into '{scene.name}'.");
                    return;
                }
                dragon = Object.Instantiate(prefab, player.transform.position + SpawnOffset, Quaternion.identity)
                    .GetComponent<CompanionController>();
            }

            dragon.JoinPlayer(snapToPlayer: spawned);
        }
    }
}
