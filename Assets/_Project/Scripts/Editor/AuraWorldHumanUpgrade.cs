using System.Linq;
using AuraWorld.Core;
using AuraWorld.Player;
using AuraWorld.World;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AuraWorld.Editor
{
    /// <summary>
    /// Gerçekçi insan oranlı karakterler (Human_Soldier animasyonlu + Human_RPM yüz/kıyafet)
    /// ve gerçek Idle / Walk / Run AnimatorController kurulumu.
    /// </summary>
    public static class AuraWorldHumanUpgrade
    {
        private const string SoldierPath = "Assets/_Project/Art/Characters/Human_Soldier.fbx";
        private const string RpmPath = "Assets/_Project/Art/Characters/Human_RPM.fbx";
        private const string ControllerPath = "Assets/_Project/Art/Characters/AuraHumanAnimator.controller";

        [MenuItem("AURA WORLD/Gerçekçi İnsan + Animasyon Yükselt")]
        public static void ApplyHumanUpgrade()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            ConfigureSoldierLoopingClips();
            var controller = CreateOrUpdateAnimatorController();

            UpgradeScene("Assets/_Project/Scenes/02_AuraWorldHub.unity", controller, isDungeon: false);
            UpgradeScene("Assets/_Project/Scenes/03_DungeonGolem.unity", controller, isDungeon: true);

            AssetDatabase.SaveAssets();
            Debug.Log("[HumanUpgrade] Gerçekçi insan modelleri ve Idle/Walk/Run AnimatorController başarıyla uygulandı.");
        }

        private static void ConfigureSoldierLoopingClips()
        {
            var importer = AssetImporter.GetAtPath(SoldierPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"[HumanUpgrade] ModelImporter bulunamadı: {SoldierPath}");
                return;
            }

            var clips = importer.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;

            foreach (var c in clips)
            {
                c.loopTime = true;
            }
            importer.clipAnimations = clips;
            importer.importAnimation = true;
            importer.SaveAndReimport();
            Debug.Log($"[HumanUpgrade] Soldier klipleri loop ayarlandı: {string.Join(", ", clips.Select(c => c.name))}");
        }

        private static AnimatorController CreateOrUpdateAnimatorController()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(SoldierPath);
            var animClips = assets.OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToList();

            AnimationClip idleClip = animClips.FirstOrDefault(c => c.name.ToLowerInvariant().Contains("idle"));
            AnimationClip walkClip = animClips.FirstOrDefault(c => c.name.ToLowerInvariant().Contains("walk"));
            AnimationClip runClip = animClips.FirstOrDefault(c => c.name.ToLowerInvariant().Contains("run"));

            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
            {
                AssetDatabase.DeleteAsset(ControllerPath);
            }

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);

            var sm = ctrl.layers[0].stateMachine;
            var idle = sm.AddState("Idle");
            idle.motion = idleClip;
            sm.defaultState = idle;

            var walk = sm.AddState("Walk");
            walk.motion = walkClip != null ? walkClip : idleClip;

            var run = sm.AddState("Run");
            run.motion = runClip != null ? runClip : walkClip;

            var tIdleWalk = idle.AddTransition(walk);
            tIdleWalk.hasExitTime = false;
            tIdleWalk.duration = 0.16f;
            tIdleWalk.AddCondition(AnimatorConditionMode.Greater, 0.25f, "Speed");

            var tWalkIdle = walk.AddTransition(idle);
            tWalkIdle.hasExitTime = false;
            tWalkIdle.duration = 0.18f;
            tWalkIdle.AddCondition(AnimatorConditionMode.Less, 0.2f, "Speed");

            var tWalkRun = walk.AddTransition(run);
            tWalkRun.hasExitTime = false;
            tWalkRun.duration = 0.16f;
            tWalkRun.AddCondition(AnimatorConditionMode.Greater, 4.2f, "Speed");

            var tRunWalk = run.AddTransition(walk);
            tRunWalk.hasExitTime = false;
            tRunWalk.duration = 0.18f;
            tRunWalk.AddCondition(AnimatorConditionMode.Less, 3.8f, "Speed");

            EditorUtility.SetDirty(ctrl);
            Debug.Log($"[HumanUpgrade] Animator clips -> Idle={idleClip?.name}, Walk={walkClip?.name}, Run={runClip?.name}");
            return ctrl;
        }

        private static void UpgradeScene(string scenePath, AnimatorController ctrl, bool isDungeon)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var soldierPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SoldierPath);
            var rpmPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RpmPath);
            if (soldierPrefab == null)
            {
                Debug.LogError("[HumanUpgrade] Human_Soldier.fbx yüklenemedi!");
                return;
            }

            // 1. Upgrade Player to realistic animated Soldier
            var playerGo = GameObject.Find("Player");
            if (playerGo != null)
            {
                var pc = playerGo.GetComponent<PlayerController>();
                var visRoot = playerGo.transform.Find("VisualRoot");
                if (visRoot != null)
                {
                    for (int i = visRoot.childCount - 1; i >= 0; i--)
                        Object.DestroyImmediate(visRoot.GetChild(i).gameObject);

                    var model = Object.Instantiate(soldierPrefab, visRoot);
                    model.name = "Visual_HumanSoldier";
                    model.transform.localPosition = Vector3.zero;
                    model.transform.localRotation = Quaternion.identity;
                    var anim = model.GetComponentInChildren<Animator>();
                    if (anim != null)
                    {
                        anim.runtimeAnimatorController = ctrl;
                        anim.applyRootMotion = false;
                    }
                }
                if (pc != null)
                {
                    // Swap class visual pool to realistic human models (distinguished with armor tint at runtime later)
                    pc.ConfigureCameraAndModels(
                        Camera.main != null ? Camera.main.transform : null,
                        visRoot,
                        soldierPrefab,
                        rpmPrefab != null ? rpmPrefab : soldierPrefab,
                        soldierPrefab,
                        rpmPrefab != null ? rpmPrefab : soldierPrefab,
                        soldierPrefab,
                        ctrl);
                }
            }

            // 2. Upgrade Story NPCs to realistic humans with distinct tints & live Idle animation
            if (!isDungeon)
            {
                var npcsRoot = GameObject.Find("Story_NPCs");
                if (npcsRoot != null)
                {
                    var oldData = new (string name, Vector3 pos, float rotY, int ch, string line)[]
                    {
                        ("NPC_DemirciUsta", new Vector3(-11.5f, 0f, -13.5f), 35f, 1, "Hoş geldin Aura Muhafızı! İlk destek kılıcın ve tılsımın örste hazır."),
                        ("NPC_SimyaciElara", new Vector3(12.2f, 0f, -13.5f), -30f, 0, "10 Ay Kristali toplayıp [C] Zanaat ekranında Büyüme İksiri üret."),
                        ("NPC_RehberLyra", new Vector3(5.0f, 0f, -13.0f), -20f, 0, "Fısıltı Mağarası'ndaki Kadim Taş Golem'i yenerek zindanı temizle!"),
                        ("NPC_NobetciKaptan", new Vector3(-14.0f, 0f, -26.0f), 15f, 0, "Kuzeydeki Gökyüzü Mührü Tapınağı seni bekliyor!"),
                        ("NPC_ArsivciOrin", new Vector3(6.5f, 0f, 2.2f), -45f, 0, "Aura Kroniği'ni takip et; son sınav [Elit] Rün Golemi!"),
                        ("NPC_TuccarKaan", new Vector3(-5.0f, 0f, 2.8f), 42f, 0, "Dünya Pazarı her zaman açık!")
                    };

                    Object.DestroyImmediate(npcsRoot);
                    var newRoot = new GameObject("Story_NPCs");

                    for (int i = 0; i < oldData.Length; i++)
                    {
                        var info = oldData[i];
                        bool useRpm = (info.name == "NPC_TuccarKaan" || info.name == "NPC_ArsivciOrin") && rpmPrefab != null;
                        var inst = Object.Instantiate(useRpm ? rpmPrefab : soldierPrefab, newRoot.transform);
                        inst.name = info.name;
                        inst.transform.localPosition = info.pos;
                        inst.transform.localRotation = Quaternion.Euler(0f, info.rotY, 0f);

                        if (!useRpm)
                        {
                            var anim = inst.GetComponentInChildren<Animator>();
                            if (anim != null)
                            {
                                anim.runtimeAnimatorController = ctrl;
                                anim.applyRootMotion = false;
                            }
                        }

                        var npc = inst.AddComponent<NpcInteractable>();
                        npc.Configure(info.name, info.line, info.ch);
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, scenePath);
        }
    }
}
