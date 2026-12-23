using AuraWorld.Core;
using AuraWorld.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AuraWorld.World
{
    public class DungeonPortalTrigger : MonoBehaviour
    {
        [SerializeField] private string portalName = "Fısıltı Mağarası";
        [SerializeField] private string targetSceneName = "03_DungeonGolem";
        private bool _triggered;

        public void Configure(string pName, string sceneName)
        {
            portalName = pName;
            targetSceneName = sceneName;
        }

        private void Start()
        {
            var sc = GetComponent<SphereCollider>();
            if (sc == null)
            {
                sc = gameObject.AddComponent<SphereCollider>();
                sc.radius = 2.4f;
                sc.center = new Vector3(0f, 1.8f, 0f);
            }
            sc.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_triggered || other.GetComponentInParent<PlayerController>() == null) return;
            _triggered = true;
            if (GameSessionBootstrap.Instance != null)
                GameSessionBootstrap.Instance.LoadSceneByName(targetSceneName);
            else
                SceneManager.LoadScene(targetSceneName);
        }
    }
}
