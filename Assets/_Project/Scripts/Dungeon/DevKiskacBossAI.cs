using System;
using System.Collections;
using AuraWorld.Core;
using AuraWorld.Data;
using AuraWorld.Player;
using AuraWorld.Systems;
using AuraWorld.VFX;
using UnityEngine;

namespace AuraWorld.Dungeon
{
    /// <summary>
    /// KABUK YEMİNİ Bölüm 1 Patronu — DEV KISKAÇ (PDF Sayfa 6).
    /// Taktik: "Arkasına geç!" — Önden vuruşlar kabuğa çarpıp %50 azalır;
    /// arkasındaki parlayan mavi kristale vuruşlar 2.2x kritik hasar verir!
    /// </summary>
    public class DevKiskacBossAI : MonoBehaviour, IDamageable
    {
        public event Action<int, int, int> HpChanged;
        public event Action BossDefeated;

        [SerializeField] private int maxHp = 2200;
        public int MaxHp => maxHp;
        public int CurrentHp { get; private set; }
        public int CurrentPhase { get; private set; } = 1;
        public bool IsDead { get; private set; }
        public Vector3 WorldCenter => transform.position + Vector3.up * 1.8f;

        private PlayerController _player;
        private float _attackTimer = 2.6f;

        private void Start()
        {
            CurrentHp = maxHp;
            _player = FindAnyObjectByType<PlayerController>();
            if (GetComponent<Collider>() == null)
            {
                var box = gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 1.5f, 0f);
                box.size = new Vector3(4.6f, 3.0f, 4.4f);
            }
            HpChanged?.Invoke(CurrentHp, maxHp, CurrentPhase);
        }

        private void Update()
        {
            if (IsDead) return;
            if (_player == null) _player = FindAnyObjectByType<PlayerController>();
            if (_player == null) return;

            float dist = Vector3.Distance(transform.position, _player.transform.position);
            if (dist > 22f) return;

            Vector3 toP = _player.transform.position - transform.position;
            toP.y = 0f;
            if (toP.sqrMagnitude > 0.1f)
            {
                float turnRate = CurrentPhase == 2 ? 1.5f : 0.9f; // Slow enough to flank!
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toP), Time.deltaTime * turnRate);
            }

            _attackTimer -= Time.deltaTime;
            if (_attackTimer <= 0f && dist < 9.5f)
            {
                _attackTimer = CurrentPhase == 2 ? 2.4f : 3.4f;
                StartCoroutine(PincerSlam());
            }
        }

        private IEnumerator PincerSlam()
        {
            Vector3 strike = transform.position + transform.forward * 3.8f;
            strike.y = 0.08f;
            SkillVFXService.Instance.SpawnShockwave(strike, 3.6f, AuraPalette.CrimsonDanger, 0.75f);
            yield return new WaitForSeconds(0.75f);
            if (IsDead || _player == null) yield break;

            SkillVFXService.Instance.SpawnShockwave(strike, 4.0f, AuraPalette.EmberOrange, 0.3f);
            if (Vector2.Distance(new Vector2(_player.transform.position.x, _player.transform.position.z), new Vector2(strike.x, strike.z)) <= 3.8f)
            {
                _player.TakeDamage(CurrentPhase == 2 ? 115f : 75f, this);
            }
        }

        public void TakeDamage(int amount, bool isCombo)
        {
            if (IsDead) return;
            bool hitFromBack = false;
            if (_player != null)
            {
                Vector3 toPlayer = (_player.transform.position - transform.position).normalized;
                float dot = Vector3.Dot(transform.forward, toPlayer);
                hitFromBack = dot < -0.15f; // Standing behind the crab!
            }

            int finalDmg = hitFromBack ? Mathf.RoundToInt(amount * 2.2f) : Mathf.RoundToInt(amount * 0.5f);
            CurrentHp = Mathf.Max(0, CurrentHp - finalDmg);
            if (_player != null) _player.SetTargetInfo("Dev Kıskaç (Arkasına Geç!)", CurrentHp, maxHp);

            SkillVFXService.Instance.SpawnDamagePopup(WorldCenter + Vector3.up * 0.9f, finalDmg, hitFromBack || isCombo);
            if (CurrentPhase == 1 && CurrentHp <= maxHp * 0.5f)
            {
                CurrentPhase = 2;
                SkillVFXService.Instance.SpawnShockwave(transform.position, 6.5f, AuraPalette.VoidPurple, 0.55f);
                GameState.Instance.RaiseDialogue("Dev Kıskaç", "Çürüme kabuğu yarıldı! Dev Kıskaç öfkelendi — arkadaki mavi kristale vur!");
            }

            HpChanged?.Invoke(CurrentHp, maxHp, CurrentPhase);
            if (CurrentHp <= 0)
            {
                IsDead = true;
                GameState.Instance.AddGold(280);
                GameState.Instance.AddInventoryItem("kadim_toz", "Kadim Toz", "Takviye", 0, 1, "S");
                GameState.Instance.AddInventoryItem("ay_yosunu", "Ay Yosunu", "Besin", 0, 2, "B");
                EggIncubationSystem.AddQuestEffort(GameState.Instance.Kabuk.egg, 15);
                GameState.Instance.CompleteQuestChapter(1);
                GameState.Instance.GrantXp(220);
                BossDefeated?.Invoke();
                SkillVFXService.Instance.SpawnBurst(WorldCenter, "star_crystal", 24);
                GameState.Instance.RaiseDialogue("Nine Maro", "Harikasın Yemin Taşıyan! Dev Kıskaç yenildi ve Kadim Toz kazandın. Yumurtanın nabzı hızlanıyor!");
                Destroy(gameObject, 0.25f);
            }
        }
    }
}
