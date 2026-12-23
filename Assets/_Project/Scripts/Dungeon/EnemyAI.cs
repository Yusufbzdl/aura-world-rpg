using System.Collections;
using AuraWorld.Core;
using AuraWorld.Data;
using AuraWorld.Player;
using AuraWorld.VFX;
using UnityEngine;

namespace AuraWorld.Dungeon
{
    /// <summary>
    /// Açık dünya düşmanı AI (Rün Golemi, Elit Rün Golemi, Kristal Elemental).
    /// Devriye -> Takip -> Kırmızı Telegraph AoE -> Saldırı -> Ölüm & Ganimet.
    /// </summary>
    public class EnemyAI : MonoBehaviour, IDamageable
    {
        public string enemyName = "Rün Golemi";
        public MonsterKind kind = MonsterKind.RuneGolem;
        public int level = 1;
        public bool isElite = false;
        public int maxHp = 360;
        public int currentHp = 360;
        public int attackDamage = 38;

        public bool IsDead { get; private set; }
        public Vector3 WorldCenter => transform.position + Vector3.up * 1.25f;

        private Vector3 _spawnPos;
        private float _patrolAngle;
        private float _attackCooldown;
        private bool _telegraphing;
        private PlayerController _player;

        public void Setup(string pName, MonsterKind pKind, int pLevel, bool elite)
        {
            enemyName = pName;
            kind = pKind;
            level = Mathf.Max(1, pLevel);
            isElite = elite;
            int baseHp = pKind == MonsterKind.RuneGolem ? (elite ? 520 : 360) : 280;
            maxHp = Mathf.RoundToInt(baseHp * (1f + (level - 1) * 0.25f));
            currentHp = maxHp;
            attackDamage = (elite ? 48 : 30) + level * 8;
        }

        private void Start()
        {
            _spawnPos = transform.position;
            currentHp = maxHp;
            _player = FindFirstObjectByType<PlayerController>();

            if (GetComponent<Collider>() == null)
            {
                var cap = gameObject.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0f, 1.1f, 0f);
                cap.radius = kind == MonsterKind.RuneGolem ? 0.8f : 0.6f;
                cap.height = 2.2f;
            }
        }

        private void Update()
        {
            if (IsDead || _telegraphing) return;
            if (_player == null) _player = FindFirstObjectByType<PlayerController>();
            if (_attackCooldown > 0f) _attackCooldown -= Time.deltaTime;

            if (kind == MonsterKind.CrystalElemental)
            {
                transform.Rotate(0f, 55f * Time.deltaTime, 0f);
            }

            if (_player != null && Vector3.Distance(transform.position, _player.transform.position) < 13f)
            {
                Vector3 dir = _player.transform.position - transform.position;
                dir.y = 0f;
                float dist = dir.magnitude;
                if (dist > 2.2f)
                {
                    dir.Normalize();
                    transform.position += dir * (3.6f * Time.deltaTime);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 8f);
                }
                else if (_attackCooldown <= 0f)
                {
                    _attackCooldown = 2.1f;
                    StartCoroutine(TelegraphAndStrike(_player));
                }
            }
            else
            {
                _patrolAngle += Time.deltaTime * 0.65f;
                Vector3 target = _spawnPos + new Vector3(Mathf.Cos(_patrolAngle) * 4f, 0f, Mathf.Sin(_patrolAngle) * 4f);
                Vector3 dir = target - transform.position;
                dir.y = 0f;
                if (dir.magnitude > 0.35f)
                {
                    dir.Normalize();
                    transform.position += dir * (1.8f * Time.deltaTime);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 5f);
                }
            }
        }

        private IEnumerator TelegraphAndStrike(PlayerController target)
        {
            _telegraphing = true;
            Vector3 strikePos = transform.position;
            SkillVFXService.Instance.SpawnShockwave(strikePos, 2.3f, AuraPalette.CrimsonDanger, 0.55f);
            yield return new WaitForSeconds(0.55f);
            _telegraphing = false;

            if (!IsDead && target != null && Vector3.Distance(transform.position, target.transform.position) <= 2.8f)
            {
                target.TakeDamage(attackDamage, this);
            }
        }

        public void TakeDamage(int amount, bool isCombo)
        {
            if (IsDead) return;
            int actual = amount;
            if (kind == MonsterKind.RuneGolem && GameState.Instance.CombatMode == CompanionCombatMode.Vanguard)
                actual = Mathf.RoundToInt(amount * 1.25f);
            else if (kind == MonsterKind.CrystalElemental && GameState.Instance.CombatMode == CompanionCombatMode.Swarm)
                actual = Mathf.RoundToInt(amount * 1.30f);

            currentHp = Mathf.Max(0, currentHp - actual);
            if (_player != null) _player.SetTargetInfo(enemyName, currentHp, maxHp);
            GameState.Instance.AdvanceEggIncubation(actual);
            SkillVFXService.Instance.SpawnDamagePopup(WorldCenter + Vector3.up * 0.8f, actual, isCombo);

            // Hit squash feedback
            StopCoroutine(nameof(HitPulse));
            StartCoroutine(nameof(HitPulse));

            if (currentHp <= 0)
            {
                Die();
            }
        }

        private IEnumerator HitPulse()
        {
            Vector3 orig = Vector3.one;
            transform.localScale = orig * 1.14f;
            yield return new WaitForSeconds(0.08f);
            transform.localScale = orig;
        }

        private void Die()
        {
            IsDead = true;
            int xp = (isElite ? 80 : 40) + level * 12;
            int gold = (isElite ? 70 : 30) + level * 10;
            int cry = isElite ? 2 : 1;
            string essence = kind == MonsterKind.CrystalElemental ? "Çoğalma Özü" : (isElite ? "Mutasyon Çekirdeği" : "Yansıtma Özü");

            GameState.Instance.AddGold(gold);
            GameState.Instance.AddInventoryItem("moon_crystal", "Ay Kristali", "Malzeme", 0, cry);
            GameState.Instance.ExtractEssence(essence, 1);
            if (isElite)
            {
                GameState.Instance.AddSpareEgg("Elit Aura Yumurtası", AuraElement.MutationCrimson);
                GameState.Instance.CompleteQuestChapter(6);
            }
            GameState.Instance.GrantXp(xp);
            SkillVFXService.Instance.SpawnBurst(WorldCenter, "star_crystal", 16);
            Destroy(gameObject, 0.1f);
        }
    }
}
