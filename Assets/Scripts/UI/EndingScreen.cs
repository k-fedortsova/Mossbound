using System.Collections;
using Mossbound.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Mossbound.UI
{
    public class EndingScreen : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float delay = 10f;
        [SerializeField] private string nextSceneName = "Level01";
        [SerializeField] private bool resetGoldOnExit = true;

#if UNITY_EDITOR
        [Header("Або просто перетягни сцену сюди")]
        [SerializeField] private SceneAsset nextScene;

        private void OnValidate()
        {
            if (nextScene != null)
                nextSceneName = nextScene.name;
        }
#endif

        private IEnumerator Start()
        {
            yield return new WaitForSeconds(delay);

            if (resetGoldOnExit)
                PlayerGold.ResetGold();

            if (!string.IsNullOrEmpty(nextSceneName) && Application.CanStreamedLevelBeLoaded(nextSceneName))
            {
                SceneManager.LoadScene(nextSceneName);
            }
            else
            {
                Debug.LogWarning($"{nameof(EndingScreen)}: сцена '{nextSceneName}' не знайдена в Build Profiles.", this);
            }
        }
    }
}