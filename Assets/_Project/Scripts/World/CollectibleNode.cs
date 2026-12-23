using AuraWorld.Core;
using AuraWorld.Player;
using AuraWorld.VFX;
using UnityEngine;

namespace AuraWorld.World
{
    public class CollectibleNode : MonoBehaviour
    {
        private bool _collected;

        private void Start()
        {
            var sc = GetComponent<SphereCollider>();
            if (sc == null)
            {
                sc = gameObject.AddComponent<SphereCollider>();
                sc.radius = 2.0f;
                sc.center = new Vector3(0f, 0.9f, 0f);
            }
            sc.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected || other.GetComponentInParent<PlayerController>() == null) return;
            _collected = true;

            float dist = new Vector2(transform.position.x, transform.position.z).magnitude;
            int mult = dist >= 140f ? 2 : 1;
            GameState.Instance.AddInventoryItem("moon_crystal", "Ay Kristali", "Malzeme", 0, 1 * mult);
            SkillVFXService.Instance.SpawnBurst(transform.position + Vector3.up * 1.0f, "water_vortex", 12);
            Destroy(gameObject);
        }
    }
}
