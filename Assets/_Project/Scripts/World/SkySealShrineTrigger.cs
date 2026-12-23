using AuraWorld.Core;
using AuraWorld.Player;
using AuraWorld.VFX;
using UnityEngine;

namespace AuraWorld.World
{
    public class SkySealShrineTrigger : MonoBehaviour
    {
        private void Start()
        {
            var sc = GetComponent<SphereCollider>();
            if (sc == null)
            {
                sc = gameObject.AddComponent<SphereCollider>();
                sc.radius = 3.6f;
                sc.center = new Vector3(0f, 2.0f, 0f);
            }
            sc.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerController>() == null) return;
            if (GameState.Instance.CompleteQuestChapter(5))
            {
                SkillVFXService.Instance.SpawnShockwave(transform.position, 6.5f, AuraPalette.AuraCyan, 0.55f);
                SkillVFXService.Instance.SpawnBurst(transform.position + Vector3.up * 2.5f, "water_vortex", 20);
            }
        }
    }
}
