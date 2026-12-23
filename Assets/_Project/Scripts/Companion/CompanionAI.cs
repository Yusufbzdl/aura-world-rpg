using AuraWorld.Core;
using AuraWorld.Data;
using AuraWorld.Player;
using AuraWorld.VFX;
using UnityEngine;

namespace AuraWorld.Companion
{
    /// <summary>
    /// 3 Savaş Modlu Yoldaş AI:
    /// - Vanguard: En yakın düşmana otomatik büyü atışı
    /// - Swarm: Oyuncu çevresinde AoE şok dalgası
    /// - ArmorFusion: Oyuncuya yakın süzülür ve sürekli iyileştirir
    /// </summary>
    public class CompanionAI : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private float followSpeed = 8.5f;

        private float _timer = 1.6f;
        private float _healAccum;

        public void SetPlayer(PlayerController target) => player = target;

        private void Start()
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
        }

        private void Update()
        {
            if (player == null) return;
            var mode = GameState.Instance.CombatMode;

            float dist = mode == CompanionCombatMode.ArmorFusion ? 1.0f : 1.85f;
            float height = mode == CompanionCombatMode.ArmorFusion ? 1.55f : 1.75f;
            float bob = Mathf.Sin(Time.time * 3.0f) * 0.18f;
            Vector3 offset = mode == CompanionCombatMode.Swarm
                ? new Vector3(Mathf.Cos(Time.time * 1.4f) * dist, height + bob, Mathf.Sin(Time.time * 1.4f) * dist)
                : new Vector3(dist, height + bob, -dist * 0.45f);

            Vector3 desired = player.transform.position + offset;
            transform.position = Vector3.Lerp(transform.position, desired, Mathf.Clamp01(Time.deltaTime * followSpeed));
            transform.LookAt(player.transform.position + Vector3.up * 1.4f);

            if (mode == CompanionCombatMode.ArmorFusion)
            {
                _healAccum += Time.deltaTime * 8f;
                if (_healAccum >= 1f)
                {
                    float h = Mathf.Floor(_healAccum);
                    _healAccum -= h;
                    player.Heal(h);
                }
                return;
            }

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;

            int baseAtk = GameState.Instance.ActiveCompanion != null ? GameState.Instance.ActiveCompanion.baseAttack : 40;
            if (mode == CompanionCombatMode.Vanguard)
            {
                _timer = 2.2f;
                var target = FindNearestDamageable(15f);
                if (target != null)
                {
                    int dmg = Mathf.RoundToInt(baseAtk * 1.25f);
                    SkillVFXService.Instance.SpawnProjectile(transform.position, target.WorldCenter, "water_vortex", false, () =>
                    {
                        if (target != null && !target.IsDead) target.TakeDamage(dmg, false);
                    });
                }
            }
            else if (mode == CompanionCombatMode.Swarm)
            {
                _timer = 3.0f;
                var hits = Physics.OverlapSphere(player.transform.position, 7.5f);
                bool any = false;
                int dmg = Mathf.RoundToInt(baseAtk * 0.85f);
                foreach (var h in hits)
                {
                    var d = h.GetComponentInParent<IDamageable>();
                    if (d != null && !d.IsDead)
                    {
                        d.TakeDamage(dmg, false);
                        any = true;
                    }
                }
                if (any) SkillVFXService.Instance.SpawnShockwave(player.transform.position, 7.5f, AuraPalette.AuraCyan, 0.42f);
            }
        }

        private IDamageable FindNearestDamageable(float maxRange)
        {
            IDamageable best = null;
            float bestDist = maxRange;
            var hits = Physics.OverlapSphere(player.transform.position, maxRange);
            foreach (var h in hits)
            {
                var d = h.GetComponentInParent<IDamageable>();
                if (d == null || d.IsDead) continue;
                float dist = Vector3.Distance(player.transform.position, d.WorldCenter);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = d;
                }
            }
            return best;
        }
    }
}
