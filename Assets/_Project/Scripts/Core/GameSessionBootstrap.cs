using AuraWorld.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AuraWorld.Core
{
    /// <summary>
    /// Oyun oturumunun temel başlatıcısı: GameState'i otomatik kayıt ile açar ve
    /// güvenli sahne geçişlerini sağlar.
    /// </summary>
    public class GameSessionBootstrap : MonoBehaviour
    {
        public static GameSessionBootstrap Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (GameState.Instance.LoadNow(out string status))
            {
                Debug.Log($"[GameSessionBootstrap] {status}");
            }
            GameState.Instance.AutoSaveEnabled = true;
        }

        public void LoadSceneByName(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return;
            SceneManager.LoadScene(sceneName);
        }

        private void OnApplicationQuit()
        {
            GameState.Instance.SaveNow();
        }
    }
}
