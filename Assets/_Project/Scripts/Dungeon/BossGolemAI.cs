using System;
using System.Collections;
using AuraWorld.Core;
using AuraWorld.Data;
using AuraWorld.Player;
using AuraWorld.Systems;
using AuraWorld.VFX;
using AuraWorld.World;
using UnityEngine;

namespace AuraWorld.Dungeon
{
    /// <summary>
    /// Ancient Stone Golem — Faz değiştiren dev 3D zindan bossu (Blender 5.3.1 hero modeli).
    /// Faz 1 -> Faz 2 (%50 HP altı öfke modu, daha hızlı slam + kırmızı core ışığı).
    /// Ölünce Kadim Golem Yumurtası + Bölüm 2 tamamlama + çıkış portalı açar.
    /// </summary>
    public class BossGolemAI : MonoBehaviour, IDamageable
    {
        public event Action<int, int, int> HpChanged; // current, max, phase
        public event Action BossDefeated;

        [SerializeField] private int maxHp = 5000;
        [SerializeField] private Light coreLight;
        [SerializeField] private GameObject exitPortalPrefab;

        public int MaxHp => maxHp;
        public int CurrentHp { get; private set; }
        public int CurrentPhase { get; private set; } = 1;
        public bool IsDead { get; private set; }
        public Vector3 WorldCenter => transform.position + Vector3.up * 2.8f;

        private float _attackTimer = 2.8f;
        private int _scaledDamage = 90;
        private string _displayName = "Ancient Stone Golem";
        private Vector3 _basePos;
        private PlayerController _player;

        public void SetExitPortalPrefab(GameObject portalPrefab) => exitPortalPrefab = portalPrefab;

        private void Start()
        {
            if (DungeonSystem.ActiveRun != null && DungeonSystem.ActiveRun.isActive)
            {
                maxHp = Mathf.Max(500, DungeonSystem.ActiveRun.scaledBossHp);
                _scaledDamage = Mathf.Max(45, DungeonSystem.ActiveRun.scaledBossAtk);
                _displayName = $"{DungeonSystem.ActiveRun.bossName} [{DungeonSystem.GetDifficulty(DungeonSystem.ActiveRun.difficulty).label}]";
            }
            CurrentHp = maxHp;
            _basePos = transform.position;
            if (coreLight == null) coreLight = GetComponentInChildren<Light>();
            _player = FindAnyObjectByType<PlayerController>();

            if (GetComponent<Collider>() == null)
            {
                var box = gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 2.6f, 0f);
                box.size = new Vector3(4.2f, 5.2f, 2.8f);
            }

            HpChanged?.Invoke(CurrentHp, maxHp, CurrentPhase);
        }

        private void Update()
        {
            if (IsDead) return;
            if (_player == null) _player = FindFirstObjectByType<PlayerController>();

            float speed = CurrentPhase == 2 ? 2.4f : 1.15f;
            transform.position = _basePos + Vector3.up * (Mathf.Sin(Time.time * speed * 1.8f) * 0.08f);

            if (_player != null)
            {
                Vector3 toP = _player.transform.position - transform.position;
                toP.y = 0f;
                if (toP.sqrMagnitude > 0.1f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toP), Time.deltaTime * 2.4f);
                }
            }

            _attackTimer -= Time.deltaTime;
            if (_attackTimer <= 0f)
            {
                _attackTimer = CurrentPhase == 2 ? 2.3f : 3.5f;
                StartCoroutine(PerformSlam());
            }
        }

        private IEnumerator PerformSlam()
        {
            if (_player == null) yield break;
            Vector3 targetPos = new Vector3(_player.transform.position.x, 0.05f, _player.transform.position.z);
            SkillVFXService.Instance.SpawnShockwave(targetPos, 4.4f, AuraPalette.CrimsonDanger, 0.95f);
            yield return new WaitForSeconds(0.95f);
            if (IsDead) yield break;

            SkillVFXService.Instance.SpawnShockwave(targetPos, 4.8f, AuraPalette.EmberOrange, 0.35f);
            SkillVFXService.Instance.SpawnBurst(targetPos + Vector3.up * 0.6f, "flame_shield", 16);
            SkillVFXService.Instance.CameraShake(0.28f, 0.22f);

            if (_player != null && Vector2.Distance(
                    new Vector2(_player.transform.position.x, _player.transform.position.z),
                    new Vector2(targetPos.x, targetPos.z)) <= 4.4f)
            {
                _player.TakeDamage(CurrentPhase == 2 ? _scaledDamage * 1.4f : _scaledDamage, this);
            }
        }

        public void TakeDamage(int amount, bool isCombo)
        {
            if (IsDead || CurrentHp <= 0) return;

            CurrentHp = Mathf.Max(0, CurrentHp - amount);
            if (_player != null) _player.SetTargetInfo(_displayName, CurrentHp, maxHp);
            SkillVFXService.Instance.SpawnDamagePopup(WorldCenter + Vector3.up * 0.9f, amount, isCombo);

            if (CurrentPhase == 1 && CurrentHp <= maxHp * 0.5f)
            {
                CurrentPhase = 2;
                if (coreLight != null)
                {
                    coreLight.color = AuraPalette.EmberOrange;
                    coreLight.intensity = 6.0f;
                }
                SkillVFXService.Instance.SpawnShockwave(transform.position, 8.0f, AuraPalette.EmberOrange, 0.55f);
                SkillVFXService.Instance.CameraShake(0.35f, 0.3f);
            }

            HpChanged?.Invoke(CurrentHp, maxHp, CurrentPhase);
            if (CurrentHp <= 0)
            {
                StartCoroutine(DieSequence());
            }
        }

        private IEnumerator DieSequence()
        {
            IsDead = true;
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = false;

            if (DungeonSystem.ActiveRun != null && DungeonSystem.ActiveRun.isActive)
            {
                string rewardMsg = DungeonSystem.CompleteActiveRun(GameState.Instance);
                if (!string.IsNullOrEmpty(rewardMsg))
                    GameState.Instance.RaiseDialogue("Zindan Tamamlandı!", rewardMsg);
            }
            else
            {
                GameState.Instance.AddSpareEgg("Kadim Golem Yumurtası", AuraElement.HolyGold);
                GameState.Instance.CompleteQuestChapter(2);
            }
            BossDefeated?.Invoke();
            SkillVFXService.Instance.SpawnBurst(WorldCenter, "star_crystal", 24);

            // Spawn return portal to Kıyıköy
            if (exitPortalPrefab != null)
            {
                var p = Instantiate(exitPortalPrefab, new Vector3(0f, 0f, -10f), Quaternion.identity);
                p.name = "Portal_ReturnKiyikoy";
                var trig = p.AddComponent<DungeonPortalTrigger>();
                trig.Configure("Kıyıköy'e Dönüş", "03_Kiyikoy");
            }

            float t = 0f;
            Vector3 startPos = transform.position;
            Quaternion startRot = transform.rotation;
            while (t < 1.1f)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / 1.1f);
                transform.position = Vector3.Lerp(startPos, startPos + Vector3.down * 4.5f, u * u);
                transform.rotation = Quaternion.Slerp(startRot, startRot * Quaternion.Euler(70f, 0f, 0f), u);
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
