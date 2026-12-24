using System;
using System.Collections.Generic;
using AuraWorld.Core;
using AuraWorld.Data;
using AuraWorld.Systems;
using AuraWorld.VFX;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AuraWorld.Player
{
    /// <summary>
    /// KABUK YEMİNİ v1.0 Oyuncu Kontrolcüsü (PDF Sayfa 7 & 9 birebir):
    /// - WASD hareket, Caps Lock yürü/koş (2 / 5 m/sn), Shift depar (7,5 m/sn, 10 SP/sn)
    /// - Space zıplama (~1 m) + Lv.30+ süzülme, Ctrl+yön kaçınma (4m, 25 SP, i-frame)
    /// - R binek (10 m/sn, savaşta binilmez!), F etkileşim, C su altı dalma (nefes barı, Medli +100%)
    /// - 1–8 tam yetenek çubuğu + Mana, Q savunma/parry, Sol tık 3'lü kombo
    /// - UI tıklama kilidi (IsPointerOverGameObject), kamera duvar çarpışması (SphereCast)
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public const float WalkSpeed = 2.0f;
        public const float JogSpeed = 5.0f;
        public const float SprintSpeed = 7.5f;
        public const float MountSpeed = 10.0f;
        public const float JumpSpeed = 6.2f; // ~1 m height with gravity 19
        public const float Gravity = 19.0f;

        public event Action<float, float, float, float> StatsChanged;
        public event Action<int, string> SupportSkillCast;
        public event Action InteractPressed;

        [Header("Stats")]
        [SerializeField] private float maxHp = 1000f;
        [SerializeField] private float maxMana = 120f;
        [SerializeField] private float maxStamina = 100f;
        public float Hp { get; private set; } = 1000f;
        public float MaxHp => maxHp;
        public float Mana { get; private set; } = 120f;
        public float MaxMana => maxMana;
        public float Stamina { get; private set; } = 100f;
        public float MaxStamina => maxStamina;
        public float Breath { get; private set; } = 100f;
        public float MaxBreath => GameState.Instance.Kabuk.race == RaceId.Medli ? 200f : 100f;

        [Header("Camera")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float cameraHeight = 1.65f;
        [SerializeField] private float cameraDistance = 6.0f;
        [SerializeField] private float mouseSensitivity = 0.14f;

        [Header("Class Models & Animator")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private RuntimeAnimatorController humanAnimatorController;
        [SerializeField] private GameObject knightModel;
        [SerializeField] private GameObject mageModel;
        [SerializeField] private GameObject barbarianModel;
        [SerializeField] private GameObject rogueModel;
        [SerializeField] private GameObject rogueHoodedModel;

        public bool IsMounted { get; private set; }
        public bool IsWalkMode { get; private set; }
        public bool IsGliding { get; private set; }
        public bool IsInCombat => _combatTimer > 0f;
        public bool InputBlocked { get; set; }
        public IDamageable CurrentTarget { get; private set; }
        public float CurrentTargetTimer { get; private set; }
        public string ActiveTargetName { get; private set; } = "";
        public int ActiveTargetHp { get; private set; }
        public int ActiveTargetMaxHp { get; private set; }

        private CharacterController _cc;
        private Vector3 _velocity;
        private float _coyoteTimer;
        private float _dodgeTimer;
        private Vector3 _dodgeDir;
        private float _invulnTimer;
        private float _parryTimer;
        private float _staminaDelay;
        private float _comboCooldown;
        private float _comboResetTimer;
        private int _comboStep;
        private float _combatTimer;
        private float _yaw;
        private float _pitch = 16f;
        private Vector2 _externalMoveInput;
        private GameObject _activeVisual;
        private Animator _animator;
        private float _currentAnimSpeed;
        private float _lastSentHp, _lastSentStam;
        private float _autoSaveTick;

        private readonly float[] _skillCooldowns = new float[8];

        public static string ResolveModelKeyForClass(string classId) => classId switch
        {
            "warrior" or "dragon_knight" or "muhafiz" => "knight",
            "mage" or "time_keeper" or "star_architect" or "spirit_shaman" or "buyucu" or "sifaci" => "mage",
            "runesmith" => "barbarian",
            "archer" or "shadow_hunter" or "okcu" => "rogue_hooded",
            "assassin" or "void_sovereign" or "wind_bard" or "golge_avci" => "rogue",
            _ => "knight"
        };

        public void ConfigureCameraAndModels(
            Transform cam,
            Transform visRoot,
            GameObject knight,
            GameObject mage,
            GameObject barbarian,
            GameObject rogue,
            GameObject rogueHooded,
            RuntimeAnimatorController animController = null)
        {
            cameraTransform = cam;
            visualRoot = visRoot;
            knightModel = knight;
            mageModel = mage;
            barbarianModel = barbarian;
            rogueModel = rogue;
            rogueHoodedModel = rogueHooded;
            if (animController != null) humanAnimatorController = animController;
        }

        public void SetAnimatorController(RuntimeAnimatorController controller)
        {
            humanAnimatorController = controller;
            if (_animator != null) _animator.runtimeAnimatorController = controller;
        }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            Hp = maxHp;
            Mana = maxMana;
            Stamina = maxStamina;
            Breath = MaxBreath;
            _yaw = transform.eulerAngles.y;
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }

        private void Start()
        {
            GameState.Instance.ClassChanged += OnClassChanged;
            GameState.Instance.PlayerRestoreRequested += OnPlayerRestoreRequested;
            ApplyClassVisual(GameState.Instance.ActiveClass);
            if (visualRoot != null)
            {
                float hScale = Mathf.Clamp(GameState.Instance.Kabuk.heightScale, 0.88f, 1.14f);
                visualRoot.localScale = Vector3.one * hScale;
            }
            EmitStatsIfChanged(force: true);
        }

        private void OnDestroy()
        {
            GameState.Instance.ClassChanged -= OnClassChanged;
            GameState.Instance.PlayerRestoreRequested -= OnPlayerRestoreRequested;
            GameState.Instance.FlushPendingSave();
        }

        private void OnPlayerRestoreRequested(float hpGain, float spGain)
        {
            Hp = Mathf.Min(maxHp, Hp + hpGain);
            Stamina = Mathf.Min(maxStamina, Stamina + spGain);
            Mana = Mathf.Min(maxMana, Mana + spGain * 0.6f);
            SkillVFXService.Instance.SpawnBurst(transform.position + Vector3.up * 1.1f, "star_crystal", 14);
            EmitStatsIfChanged(force: true);
        }

        private void OnClassChanged(ClassData cls) => ApplyClassVisual(cls);

        public void ApplyHeroClassVisual(HeroClassId heroClass)
        {
            string key = heroClass switch
            {
                HeroClassId.Buyucu or HeroClassId.Sifaci => "mage",
                HeroClassId.Okcu => "rogue_hooded",
                HeroClassId.GolgeAvci => "rogue",
                _ => "knight"
            };
            InstantiateVisualByKey(key);
        }

        private void ApplyClassVisual(ClassData cls)
        {
            if (visualRoot == null) return;
            string key = GameState.Instance.Kabuk != null
                ? GameState.Instance.Kabuk.heroClass switch
                {
                    HeroClassId.Buyucu or HeroClassId.Sifaci => "mage",
                    HeroClassId.Okcu => "rogue_hooded",
                    HeroClassId.GolgeAvci => "rogue",
                    _ => ResolveModelKeyForClass(cls?.classId ?? "muhafiz")
                }
                : ResolveModelKeyForClass(cls?.classId ?? "warrior");
            InstantiateVisualByKey(key);
        }

        private void InstantiateVisualByKey(string key)
        {
            if (visualRoot == null) return;
            GameObject prefab = key switch
            {
                "mage" => mageModel,
                "barbarian" => barbarianModel,
                "rogue" => rogueModel,
                "rogue_hooded" => rogueHoodedModel,
                _ => knightModel
            };
            if (prefab == null) return;

            for (int i = visualRoot.childCount - 1; i >= 0; i--)
                Destroy(visualRoot.GetChild(i).gameObject);

            _activeVisual = Instantiate(prefab, visualRoot);
            _activeVisual.name = $"Visual_{key}";
            _activeVisual.transform.localPosition = Vector3.zero;
            // Blender Soldier/Hero FBXs face local -Z; rotate 180° so character faces forward (+Z / moveDir)!
            _activeVisual.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            _animator = _activeVisual.GetComponentInChildren<Animator>();
            if (_animator != null && humanAnimatorController != null)
            {
                _animator.runtimeAnimatorController = humanAnimatorController;
                _animator.applyRootMotion = false;
            }
        }

        public void SetTargetInfo(string targetName, int hp, int maxHpVal)
        {
            ActiveTargetName = targetName;
            ActiveTargetHp = hp;
            ActiveTargetMaxHp = maxHpVal;
            CurrentTargetTimer = 6.0f;
        }

        public void SetExternalMoveInput(Vector2 move) => _externalMoveInput = Vector2.ClampMagnitude(move, 1f);
        public void TriggerJump()
        {
            if (_coyoteTimer > 0f)
            {
                _velocity.y = JumpSpeed;
                _coyoteTimer = 0f;
                IsGliding = false;
            }
            else if (GameState.Instance.PlayerLevel >= 30 && _velocity.y < 0f)
            {
                IsGliding = !IsGliding; // Lv.30+ kanat pelerini süzülmesi!
            }
        }
        public void TriggerDodge() => TryDodge();
        public void TriggerParry() => TryParry();
        public void TriggerMeleeAttack() => PerformMeleeCombo();
        public void TriggerSkillSlot(int slot1Based) => CastSkillSlot(slot1Based);
        public void TriggerCycleCombatMode() => CycleCombatMode();
        public void TriggerToggleMount() => ToggleMount();
        public float GetSkillCooldownRemaining(int slot1Based) => (slot1Based >= 1 && slot1Based <= 8) ? _skillCooldowns[slot1Based - 1] : 0f;

        private void Update()
        {
            float dt = Time.deltaTime;
            TickTimers(dt);

            if (!InputBlocked)
                ReadKeyboardMouseInput();

            UpdateMovement(dt);
            UpdateCamera();
            EmitStatsIfChanged(force: false);

            // Debounced save every 4 seconds if dirty
            _autoSaveTick += dt;
            if (_autoSaveTick >= 4.0f)
            {
                _autoSaveTick = 0f;
                GameState.Instance.FlushPendingSave();
            }
        }

        private void TickTimers(float dt)
        {
            if (_invulnTimer > 0f) _invulnTimer -= dt;
            if (_parryTimer > 0f) _parryTimer -= dt;
            if (_comboCooldown > 0f) _comboCooldown -= dt;
            if (_comboResetTimer > 0f) _comboResetTimer -= dt;
            if (_combatTimer > 0f) _combatTimer -= dt;
            if (CurrentTargetTimer > 0f)
            {
                CurrentTargetTimer -= dt;
                if (CurrentTargetTimer <= 0f) { ActiveTargetName = ""; CurrentTarget = null; }
            }
            if (Mana < maxMana) Mana = Mathf.Min(maxMana, Mana + 7.5f * dt);
            for (int i = 0; i < 8; i++)
                if (_skillCooldowns[i] > 0f) _skillCooldowns[i] = Mathf.Max(0f, _skillCooldowns[i] - dt);
        }

        private static bool IsPointerOverUi()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        private void ReadKeyboardMouseInput()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            bool overUi = IsPointerOverUi();

            if (mouse != null && mouse.rightButton.isPressed && !overUi)
            {
                Vector2 delta = mouse.delta.ReadValue();
                _yaw += delta.x * mouseSensitivity;
                _pitch = Mathf.Clamp(_pitch - delta.y * mouseSensitivity, -12f, 54f);
            }
            if (mouse != null && !overUi)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                    cameraDistance = Mathf.Clamp(cameraDistance - Mathf.Sign(scroll) * 0.65f, 3.0f, 11.5f);
                if (mouse.leftButton.wasPressedThisFrame)
                    PerformMeleeCombo();
            }

            if (kb == null) return;
            if (kb.capsLockKey.wasPressedThisFrame)
            {
                IsWalkMode = !IsWalkMode;
                GameState.Instance.Kabuk.walkToggleActive = IsWalkMode;
            }
            if (kb.spaceKey.wasPressedThisFrame) TriggerJump();
            if (kb.leftCtrlKey.wasPressedThisFrame) TryDodge();
            if (kb.qKey.wasPressedThisFrame) TryParry();
            if (kb.rKey.wasPressedThisFrame) ToggleMount();
            if (kb.fKey.wasPressedThisFrame) InteractPressed?.Invoke();
            if (kb.eKey.wasPressedThisFrame) InteractPressed?.Invoke();

            if (kb.digit1Key.wasPressedThisFrame) CastSkillSlot(1);
            if (kb.digit2Key.wasPressedThisFrame) CastSkillSlot(2);
            if (kb.digit3Key.wasPressedThisFrame) CastSkillSlot(3);
            if (kb.digit4Key.wasPressedThisFrame) CastSkillSlot(4);
            if (kb.digit5Key.wasPressedThisFrame) CastSkillSlot(5);
            if (kb.digit6Key.wasPressedThisFrame) CastSkillSlot(6);
            if (kb.digit7Key.wasPressedThisFrame) CastSkillSlot(7);
            if (kb.digit8Key.wasPressedThisFrame) CastSkillSlot(8);
        }

        private Vector2 GetMoveInput()
        {
            if (InputBlocked) return Vector2.zero;
            Vector2 v = _externalMoveInput;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x -= 1f;
            }
            return Vector2.ClampMagnitude(v, 1f);
        }

        private void UpdateMovement(float dt)
        {
            if (_cc.isGrounded)
            {
                _coyoteTimer = 0.12f;
                IsGliding = false;
                if (_velocity.y < 0f) _velocity.y = -2f;
            }
            else
            {
                _coyoteTimer = Mathf.Max(0f, _coyoteTimer - dt);
                float g = IsGliding ? Gravity * 0.18f : Gravity;
                _velocity.y -= g * dt;
                if (IsGliding && _velocity.y < -2.2f) _velocity.y = -2.2f;
            }

            Vector2 inp = GetMoveInput();
            Quaternion camYawRot = Quaternion.Euler(0f, _yaw, 0f);
            Vector3 moveDir = camYawRot * new Vector3(inp.x, 0f, inp.y);
            if (moveDir.sqrMagnitude > 0.001f) moveDir.Normalize();

            var kb = Keyboard.current;
            bool sprint = kb != null && kb.leftShiftKey.isPressed && moveDir.sqrMagnitude > 0.01f && Stamina > 0f && _staminaDelay <= 0f;
            bool walk = IsWalkMode || (kb != null && kb.leftAltKey.isPressed);

            Vector3 horiz;
            if (_dodgeTimer > 0f)
            {
                _dodgeTimer -= dt;
                horiz = _dodgeDir * 14.2f; // ~4m roll over 0.28s
            }
            else
            {
                float speed = IsMounted ? MountSpeed : (sprint ? SprintSpeed : (walk ? WalkSpeed : JogSpeed));
                if (sprint)
                {
                    Stamina = Mathf.Max(0f, Stamina - 10f * dt); // PDF: 10 SP/s
                    if (Stamina <= 0f) _staminaDelay = 1.6f;
                }
                horiz = moveDir * speed;
                if (moveDir.sqrMagnitude > 0.01f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Mathf.Clamp01(dt * 12f));
                }
            }

            if (!sprint && _dodgeTimer <= 0f)
            {
                if (_staminaDelay > 0f) _staminaDelay -= dt;
                else if (Stamina < maxStamina) Stamina = Mathf.Min(maxStamina, Stamina + 20f * dt); // PDF: 20 SP/s
            }

            // Swimming breath simulation if below sea level
            if (transform.position.y < -0.25f)
            {
                Breath = Mathf.Max(0f, Breath - 8f * dt);
                if (Breath <= 0f) TakeDamage(20f * dt);
            }
            else
            {
                Breath = Mathf.Min(MaxBreath, Breath + 30f * dt);
            }

            _cc.Move((horiz + new Vector3(0f, _velocity.y, 0f)) * dt);

            float targetAnimSpeed = new Vector2(horiz.x, horiz.z).magnitude;
            _currentAnimSpeed = Mathf.Lerp(_currentAnimSpeed, targetAnimSpeed, Mathf.Clamp01(dt * 10f));
            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                _animator.SetFloat("Speed", _currentAnimSpeed);
            }
        }

        private void UpdateCamera()
        {
            if (cameraTransform == null) return;
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 pivot = transform.position + Vector3.up * cameraHeight;
            Vector3 dir = -(rot * Vector3.forward);
            float dist = cameraDistance;

            // Camera wall collision prevention (never clips inside houses!)
            if (Physics.SphereCast(pivot, 0.28f, dir, out RaycastHit hit, cameraDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<PlayerController>() == null)
                    dist = Mathf.Max(1.6f, hit.distance - 0.22f);
            }

            Vector3 desired = pivot + dir * dist;
            if (desired.y < transform.position.y + 0.55f) desired.y = transform.position.y + 0.55f;
            cameraTransform.position = Vector3.Lerp(cameraTransform.position, desired, Mathf.Clamp01(Time.deltaTime * 14f));
            cameraTransform.LookAt(pivot + Vector3.up * 0.25f);
        }

        private void FireAnimTrigger(string triggerName)
        {
            if (_animator == null || _animator.runtimeAnimatorController == null) return;
            foreach (var p in _animator.parameters)
            {
                if (p.type == AnimatorControllerParameterType.Trigger && p.name == triggerName)
                {
                    _animator.SetTrigger(triggerName);
                    return;
                }
            }
        }

        private void TryDodge()
        {
            if (_dodgeTimer > 0f || Stamina < 25f) return;
            Stamina = Mathf.Max(0f, Stamina - 25f);
            if (Stamina <= 0f) _staminaDelay = 1.6f;
            _dodgeTimer = 0.28f;
            _invulnTimer = 0.26f;
            Vector2 inp = GetMoveInput();
            _dodgeDir = inp.sqrMagnitude > 0.04f
                ? (Quaternion.Euler(0f, _yaw, 0f) * new Vector3(inp.x, 0f, inp.y)).normalized
                : transform.forward;
            FireAnimTrigger("Dodge");
            SkillVFXService.Instance.SpawnShockwave(transform.position, 2.0f, AuraPalette.AuraCyan, 0.26f);
        }

        private void TryParry()
        {
            if (_parryTimer > 0f) return;
            _parryTimer = 0.50f;
            FireAnimTrigger("Parry");
            SkillVFXService.Instance.SpawnBurst(transform.position + Vector3.up * 1.1f, "mark_target", 10);
        }

        private void CycleCombatMode()
        {
            int next = ((int)GameState.Instance.CombatMode + 1) % 3;
            GameState.Instance.SetCombatMode((CompanionCombatMode)next);
        }

        private void ToggleMount()
        {
            if (IsInCombat)
            {
                GameState.Instance.RaiseDialogue("Sistem", "Savaş halindeyken bineğe binilemez!");
                return;
            }
            var comp = GameState.Instance.ActiveCompanion;
            var stage = GameState.Instance.Kabuk.GetYoldasStage(GameState.Instance.PlayerLevel);
            if (comp == null || (stage < YoldasStage.Yetiskin && !comp.CanFlyOrMount()))
            {
                GameState.Instance.RaiseDialogue("Yoldaş", "Binek için yetişkin bir yoldaş (veya B+ bağ) gerekiyor. [K] Kuluçka ekranına bak.");
                return;
            }
            IsMounted = !IsMounted;
            SkillVFXService.Instance.SpawnShockwave(transform.position, 2.6f, AuraPalette.AuraCyan, 0.35f);
        }

        private void PerformMeleeCombo()
        {
            if (_comboCooldown > 0f) return;
            _comboCooldown = 0.28f;
            _comboStep = _comboResetTimer > 0f ? (_comboStep % 3) + 1 : 1;
            _comboResetTimer = 1.15f;
            _combatTimer = 5.0f;

            FireAnimTrigger("Attack");
            string tag = _comboStep == 3 ? "water_vortex" : (_comboStep == 2 ? "flame_shield" : "shield_wall");
            int dmg = Mathf.RoundToInt((_comboStep == 3 ? 135 : 70) * GameState.Instance.GetAttackMultiplier());
            Vector3 hitCenter = transform.position + transform.forward * 2.1f + Vector3.up * 1.0f;

            SkillVFXService.Instance.SpawnShockwave(hitCenter - Vector3.up * 0.9f, _comboStep == 3 ? 2.8f : 1.9f, SkillVFXService.GetSkillColor(tag), 0.24f);
            DamageEnemiesInRadius(hitCenter, _comboStep == 3 ? 4.2f : 3.5f, dmg, _comboStep == 3, tag);
        }

        public void CastSkillSlot(int slot1Based)
        {
            if (slot1Based < 1 || slot1Based > 8) return;
            int idx = slot1Based - 1;
            if (_skillCooldowns[idx] > 0f) return;

            var clsDef = KabukYeminiCatalog.GetClass(GameState.Instance.Kabuk.heroClass);
            var skill = (clsDef != null && idx < clsDef.skills.Count) ? clsDef.skills[idx] : null;
            if (skill == null) return;

            if (Mana < skill.manaCost)
            {
                GameState.Instance.RaiseDialogue("Sistem", $"Yetersiz Mana! ({skill.name} için {skill.manaCost:F0} gerekir)");
                return;
            }

            Mana -= skill.manaCost;
            _skillCooldowns[idx] = skill.cooldown;
            _combatTimer = 5.0f;
            FireAnimTrigger("Cast");

            Vector3 center = transform.position + transform.forward * 2.2f;
            if (skill.isHeal)
            {
                Heal(220f + GameState.Instance.PlayerLevel * 20f);
                SkillVFXService.Instance.SpawnShockwave(transform.position, skill.radius, AuraPalette.Emerald, 0.45f);
                SkillVFXService.Instance.SpawnBurst(transform.position + Vector3.up * 1.1f, "star_crystal", 14);
            }
            else if (skill.isShield)
            {
                _invulnTimer = Mathf.Max(_invulnTimer, 2.2f);
                SkillVFXService.Instance.SpawnShockwave(transform.position, skill.radius, AuraPalette.AuraCyan, 0.55f);
            }
            else
            {
                int dmg = Mathf.RoundToInt(95f * skill.powerMult * GameState.Instance.GetAttackMultiplier());
                SkillVFXService.Instance.SpawnShockwave(center, skill.radius, SkillVFXService.GetSkillColor(skill.vfxTag), 0.42f);
                SkillVFXService.Instance.SpawnBurst(center + Vector3.up * 1.0f, skill.vfxTag, 14);
                DamageEnemiesInRadius(center + Vector3.up * 1.0f, skill.radius, dmg, skill.isBackstab, skill.vfxTag);
            }
            SupportSkillCast?.Invoke(slot1Based, skill.vfxTag);
        }

        private void DamageEnemiesInRadius(Vector3 center, float radius, int dmg, bool isCombo, string tag)
        {
            var hits = Physics.OverlapSphere(center, radius);
            var hitRoots = new HashSet<GameObject>();
            bool hitAny = false;

            foreach (var h in hits)
            {
                var damageable = h.GetComponentInParent<IDamageable>();
                if (damageable == null) continue;
                var mb = damageable as MonoBehaviour;
                if (mb == null || hitRoots.Contains(mb.gameObject)) continue;
                hitRoots.Add(mb.gameObject);
                CurrentTarget = damageable;
                damageable.TakeDamage(dmg, isCombo);
                hitAny = true;
            }

            if (hitAny && !GameState.Instance.Kabuk.reducedVfx)
            {
                SkillVFXService.Instance.CameraShake(isCombo ? 0.24f : 0.10f, isCombo ? 0.18f : 0.10f);
                SkillVFXService.Instance.SpawnBurst(center, tag, isCombo ? 14 : 6);
            }
        }

        public void Heal(float amount)
        {
            if (amount <= 0f || Hp <= 0f) return;
            Hp = Mathf.Min(maxHp, Hp + amount);
            EmitStatsIfChanged(force: true);
        }

        public void TakeDamage(float amount, IDamageable attacker = null)
        {
            _combatTimer = 5.0f;
            if (_parryTimer > 0f)
            {
                _parryTimer = 0f;
                GameState.Instance.ExtractEssence("Kopyalama Özü", 1);
                GameState.Instance.AdvanceEggIncubation(250f);
                SkillVFXService.Instance.SpawnShockwave(transform.position, 3.2f, AuraPalette.SunGold, 0.35f);
                SkillVFXService.Instance.CameraShake(0.18f, 0.14f);
                return;
            }

            if (_invulnTimer > 0f || Hp <= 0f) return;

            bool fusion = GameState.Instance.CombatMode == CompanionCombatMode.ArmorFusion;
            float finalDmg = amount * (fusion ? 0.5f : 1.0f);
            if (fusion && attacker != null) attacker.TakeDamage(Mathf.RoundToInt(amount * 0.45f), false);

            Hp = Mathf.Max(0f, Hp - finalDmg);
            SkillVFXService.Instance.SpawnDamagePopup(transform.position + Vector3.up * 2.2f, Mathf.RoundToInt(finalDmg), false, true);

            if (Hp <= 0f)
            {
                Hp = maxHp;
                Mana = maxMana;
                Stamina = maxStamina;
                _invulnTimer = 2.0f;
                _cc.enabled = false;
                transform.position = new Vector3(0f, 0.3f, 8.5f);
                _cc.enabled = true;
                GameState.Instance.RaiseDialogue("Sistem", "Gücün tükendi! Kıyıköy'e güvenle döndün. (Yumurtan güvende — asla kaybolmaz.)");
            }
            EmitStatsIfChanged(force: true);
        }

        private void EmitStatsIfChanged(bool force)
        {
            if (force || Mathf.Abs(Hp - _lastSentHp) > 0.5f || Mathf.Abs(Stamina - _lastSentStam) > 0.5f)
            {
                _lastSentHp = Hp;
                _lastSentStam = Stamina;
                StatsChanged?.Invoke(Hp, maxHp, Stamina, maxStamina);
            }
        }
    }

    public interface IDamageable
    {
        bool IsDead { get; }
        Vector3 WorldCenter { get; }
        void TakeDamage(int amount, bool isCombo);
    }
}
