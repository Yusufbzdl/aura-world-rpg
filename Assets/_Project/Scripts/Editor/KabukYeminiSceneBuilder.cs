using System.Linq;
using AuraWorld.Core;
using AuraWorld.Data;
using AuraWorld.Dungeon;
using AuraWorld.Player;
using AuraWorld.UI;
using AuraWorld.World;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AuraWorld.Editor
{
    /// <summary>
    /// KABUK YEMİNİ v1.0 Tam Sahne & Animasyon Üreticisi:
    /// - 01_Login.unity (Kuluçka ateşi + nabız atan yumurta)
    /// - 02_CharacterCreate.unity (4 Irk, 5 Sınıf, döndürülebilir 3B kahramanlar)
    /// - 03_Kiyikoy.unity (Turkuaz deniz, beyaz taş evler, Tilo'nun Kuluçka Dükkânı,
    ///   Yıkık Tapınak, Demirci, Nine Maro, Kaptan Dera, Seren, Tilo,
    ///   Yaban Domuzu, Çürümüş Yengeç, Dev Kıskaç boss arenası!)
    /// </summary>
    public static class KabukYeminiSceneBuilder
    {
        private const string CharDir = "Assets/_Project/Art/Characters";
        private const string KyDir = "Assets/_Project/Art/KabukYemini";
        private const string MatDir = "Assets/_Project/Art/Materials";
        private const string SceneDir = "Assets/_Project/Scenes";
        private const string CtrlPath = "Assets/_Project/Art/Characters/KabukHeroAnimator.controller";

        [MenuItem("KABUK YEMİNİ/Tüm Sahneleri Kur (Giriş + Yaratma + Kıyıköy)")]
        public static void BuildAll()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            EnsureFolders();

            ConfigureHeroClips($"{CharDir}/Hero_Knight.fbx");
            ConfigureHeroClips($"{CharDir}/Hero_Mage.fbx");
            ConfigureHeroClips($"{CharDir}/Hero_Archer.fbx");
            ConfigureHeroClips($"{CharDir}/Hero_Assassin.fbx");
            ConfigureHeroClips($"{CharDir}/Hero_Blacksmith.fbx");

            var ctrl = CreateHeroAnimatorController($"{CharDir}/Hero_Knight.fbx");

            // CRITICAL: Remap ALL FBX materials to saved KabukPBR URP Lit assets BEFORE spawning scene objects!
            KabukYeminiVisualFixer.ApplyAll();

            string loginPath = $"{SceneDir}/01_Login.unity";
            string charPath = $"{SceneDir}/02_CharacterCreate.unity";
            string kiyikoyPath = $"{SceneDir}/03_Kiyikoy.unity";
            string dungeonPath = $"{SceneDir}/03_DungeonGolem.unity";

            BuildLoginScene(loginPath);
            BuildCharCreateScene(charPath, ctrl);
            BuildKiyikoyScene(kiyikoyPath, ctrl);
            UpgradeDungeonScene(dungeonPath, ctrl);

            KabukYeminiVisualFixer.VerifyAndFixAllScenesOnly();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(loginPath, true),
                new EditorBuildSettingsScene(charPath, true),
                new EditorBuildSettingsScene(kiyikoyPath, true),
                new EditorBuildSettingsScene(dungeonPath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[KabukBuilder] 01_Login, 02_CharacterCreate, 03_Kiyikoy başarıyla oluşturuldu!");
        }

        private static void ConfigureHeroClips(string fbxPath)
        {
            var imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (imp == null) return;
            var clips = imp.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;
            foreach (var c in clips)
            {
                string ln = c.name.ToLowerInvariant();
                c.loopTime = ln.Contains("idle") || ln.Contains("walk") || ln.Contains("run");
            }
            imp.clipAnimations = clips;
            imp.importAnimation = true;
            imp.SaveAndReimport();
        }

        private static AnimatorController CreateHeroAnimatorController(string sourceFbx)
        {
            var clips = AssetDatabase.LoadAllAssetsAtPath(sourceFbx).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__")).ToList();

            AnimationClip Find(string key) => clips.FirstOrDefault(c => c.name.ToLowerInvariant().Contains(key));
            var idle = Find("idle");
            var walk = Find("walk") ?? idle;
            var run = Find("run") ?? walk;
            var atk = Find("attack");
            var cast = Find("cast");
            var parry = Find("parry");
            var dodge = Find("dodge");

            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(CtrlPath) != null)
                AssetDatabase.DeleteAsset(CtrlPath);

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(CtrlPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Cast", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Parry", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Dodge", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle"); sIdle.motion = idle; sm.defaultState = sIdle;
            var sWalk = sm.AddState("Walk"); sWalk.motion = walk;
            var sRun = sm.AddState("Run"); sRun.motion = run;

            AddCondTrans(sIdle, sWalk, "Speed", AnimatorConditionMode.Greater, 0.25f, 0.14f);
            AddCondTrans(sWalk, sIdle, "Speed", AnimatorConditionMode.Less, 0.2f, 0.16f);
            AddCondTrans(sWalk, sRun, "Speed", AnimatorConditionMode.Greater, 3.8f, 0.14f);
            AddCondTrans(sRun, sWalk, "Speed", AnimatorConditionMode.Less, 3.4f, 0.16f);

            AddTriggerState(sm, sIdle, "Attack", atk);
            AddTriggerState(sm, sIdle, "Cast", cast);
            AddTriggerState(sm, sIdle, "Parry", parry);
            AddTriggerState(sm, sIdle, "Dodge", dodge);

            EditorUtility.SetDirty(ctrl);
            Debug.Log($"[KabukBuilder] Animator klipleri: {string.Join(", ", clips.Select(c => c.name))}");
            return ctrl;
        }

        private static void AddCondTrans(AnimatorState from, AnimatorState to, string param, AnimatorConditionMode mode, float thresh, float dur)
        {
            var t = from.AddTransition(to); t.hasExitTime = false; t.duration = dur; t.AddCondition(mode, thresh, param);
        }

        private static void AddTriggerState(AnimatorStateMachine sm, AnimatorState returnTo, string trig, AnimationClip clip)
        {
            if (clip == null) return;
            var st = sm.AddState(trig); st.motion = clip;
            var any = sm.AddAnyStateTransition(st);
            any.hasExitTime = false; any.duration = 0.08f; any.AddCondition(AnimatorConditionMode.If, 0, trig);
            var back = st.AddTransition(returnTo);
            back.hasExitTime = true; back.exitTime = 0.88f; back.duration = 0.12f;
        }

        private static void BuildLoginScene(string scenePath)
        {
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("GameSessionBootstrap").AddComponent<GameSessionBootstrap>();

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.14f, 0.24f, 0.42f);
            RenderSettings.ambientEquatorColor = new Color(0.24f, 0.28f, 0.36f);
            RenderSettings.ambientGroundColor = new Color(0.10f, 0.10f, 0.14f);
            RenderSettings.fog = true; RenderSettings.fogColor = new Color(0.08f, 0.14f, 0.24f); RenderSettings.fogDensity = 0.022f;

            var ground = CreatePrim(PrimitiveType.Cylinder, "IslandBase", new Vector3(0, -0.25f, 0), new Vector3(26, 0.5f, 26), LoadOrCreateMat("Mat_KySand", new Color(0.76f, 0.72f, 0.58f), 0.85f));
            var sea = CreatePrim(PrimitiveType.Plane, "TurquoiseSea", new Vector3(0, -0.4f, 0), new Vector3(22, 1, 22), LoadMat("Mat_StylizedWater"));

            Spawn($"{KyDir}/Kiyikoy_RuinedTemple.fbx", "RuinedTemple", null, new Vector3(3.2f, 0f, 0f), -25f, 1.0f);
            var egg = Spawn($"{KyDir}/Kiyikoy_PulseEgg.fbx", "PulseEgg", null, new Vector3(3.2f, 1.72f, 0f), 0f, 1.25f);
            if (egg != null) egg.AddComponent<SimpleRotateBob>().bobAmplitude = 0.12f;
            AddLight(new Vector3(3.2f, 2.8f, -1.2f), AuraPalette.AuraCyan, 14f, 4.2f);
            AddLight(new Vector3(1.2f, 1.2f, -2.5f), AuraPalette.EmberOrange, 12f, 4.5f); // Kuluçka ateşi!

            var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(-2.6f, 3.2f, -9.2f);
            camGo.transform.LookAt(new Vector3(2.2f, 2.2f, 0f));
            var cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 52f;
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            camGo.AddComponent<AudioListener>();

            new GameObject("LoginScreenUI").AddComponent<LoginScreenUI>();
            if (ground != null && sea != null) EditorSceneManager.SaveScene(sc, scenePath);
        }

        private static void BuildCharCreateScene(string scenePath, AnimatorController ctrl)
        {
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("GameSessionBootstrap").AddComponent<GameSessionBootstrap>();

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.45f, 0.65f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.66f, 0.72f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.26f, 0.24f);

            var sun = new GameObject("Sun Light").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.4f; sun.color = AuraPalette.SunWarmIvory;
            sun.transform.rotation = Quaternion.Euler(36f, -42f, 0f);
            AddLight(new Vector3(0.5f, 2.4f, -2.8f), AuraPalette.AuraCyan, 10f, 2.4f);

            CreatePrim(PrimitiveType.Cylinder, "Pedestal", new Vector3(0, -0.15f, 0), new Vector3(3.2f, 0.3f, 3.2f), LoadOrCreateMat("Mat_KyMarble", new Color(0.84f, 0.84f, 0.80f), 0.35f));
            var stage = new GameObject("HeroStage").transform;
            stage.position = new Vector3(0.9f, 0f, 0f);

            var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(-0.2f, 1.45f, -3.6f);
            camGo.transform.LookAt(new Vector3(0.5f, 1.0f, 0f));
            camGo.AddComponent<Camera>().fieldOfView = 45f;
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            camGo.AddComponent<AudioListener>();

            var ui = new GameObject("CharacterCreateUI").AddComponent<CharacterCreateUI>();
            ui.Configure(
                stage,
                Load($"{CharDir}/Hero_Knight.fbx"),
                Load($"{CharDir}/Hero_Mage.fbx"),
                Load($"{CharDir}/Hero_Archer.fbx"),
                Load($"{CharDir}/Hero_Assassin.fbx"),
                ctrl);

            EditorSceneManager.SaveScene(sc, scenePath);
        }

        private static void BuildKiyikoyScene(string scenePath, AnimatorController ctrl)
        {
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("GameSessionBootstrap").AddComponent<GameSessionBootstrap>();

            // Warm coastal morning lighting (PDF Page 6: Turkuaz deniz, beyaz taş evler, sıcak sabah ışığı!)
            var sunGo = new GameObject("Sun Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.42f; sun.color = new Color(1.0f, 0.95f, 0.84f);
            sun.shadows = LightShadows.Soft; sunGo.transform.rotation = Quaternion.Euler(40f, -36f, 0f);
            sunGo.AddComponent<DayNightController>();

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.46f, 0.74f, 0.96f);
            RenderSettings.ambientEquatorColor = new Color(0.76f, 0.86f, 0.92f);
            RenderSettings.ambientGroundColor = new Color(0.48f, 0.44f, 0.36f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0040f; RenderSettings.fogColor = new Color(0.72f, 0.88f, 0.96f);

            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>(); vol.isGlobal = true;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Project/Data/AuraWorldGlobalVolumeProfile.asset");

            var world = new GameObject("World_Kiyikoy").transform;

            // Ground island + Turquoise ocean + wooden pier
            CreatePrim(PrimitiveType.Cube, "Kiyikoy_Ground", new Vector3(0, -0.5f, 0), new Vector3(130, 1.0f, 120), LoadOrCreateMat("Mat_KyGrass", new Color(0.40f, 0.64f, 0.34f), 0.88f), world, true);
            CreatePrim(PrimitiveType.Cylinder, "Plaza_Stone", new Vector3(0, 0.03f, 0), new Vector3(24, 0.06f, 24), LoadOrCreateMat("Mat_KyStonePlaza", new Color(0.84f, 0.82f, 0.76f), 0.68f), world, false);
            CreatePrim(PrimitiveType.Cube, "Beach_Sand", new Vector3(0, 0.02f, -38f), new Vector3(130, 0.06f, 26), LoadOrCreateMat("Mat_KySand", new Color(0.86f, 0.78f, 0.58f), 0.88f), world, true);
            CreatePrim(PrimitiveType.Plane, "TurquoiseSea", new Vector3(0, -0.18f, -92f), new Vector3(45, 1, 18), LoadMat("Mat_StylizedWater"), world, false);
            CreatePrim(PrimitiveType.Cube, "WoodenPier", new Vector3(0, 0.22f, -44f), new Vector3(4.6f, 0.28f, 16f), LoadOrCreateMat("Mat_KyWood", new Color(0.46f, 0.30f, 0.16f), 0.76f), world, true);

            // Coastal Whitewashed Stone Houses (fixed glowing windows!)
            Spawn($"{KyDir}/Kiyikoy_House_A.fbx", "House_NorthWest", world, new Vector3(-18f, 0f, -12f), 25f);
            Spawn($"{KyDir}/Kiyikoy_House_B.fbx", "House_NorthEast", world, new Vector3(18f, 0f, -12f), -25f);
            Spawn($"{KyDir}/Kiyikoy_House_A.fbx", "House_SouthWest", world, new Vector3(-22f, 0f, 14f), 115f);
            Spawn($"{KyDir}/Kiyikoy_House_B.fbx", "House_SouthEast", world, new Vector3(22f, 0f, 14f), -115f);

            // Tilo's Hatchery Shop (clean sign ABOVE valance, 3 glowing egg nests!)
            var tiloShop = Spawn($"{KyDir}/Kiyikoy_TiloShop.fbx", "Shop_TiloHatchery", world, new Vector3(-9.5f, 0f, 4.5f), 55f);
            if (tiloShop != null) tiloShop.AddComponent<NpcInteractable>().Configure("Tilo'nun Kuluçka Dükkânı", "Besin, iksir, ekipman ve açık artırma! (Yumurta şansı satılmaz.)", 0, "Market", "Dükkânı Aç");

            // Ruined Storm Temple with Pulsing Egg (Chapter 1 landmark!)
            var temple = Spawn($"{KyDir}/Kiyikoy_RuinedTemple.fbx", "RuinedTemple_Ysera", world, new Vector3(0f, 0f, 22f), 0f);
            var templeEgg = Spawn($"{KyDir}/Kiyikoy_PulseEgg.fbx", "Temple_PulseEgg", world, new Vector3(0f, 1.72f, 22f), 0f, 1.0f);
            if (templeEgg != null) templeEgg.AddComponent<SimpleRotateBob>().bobAmplitude = 0.08f;
            if (temple != null) temple.AddComponent<NpcInteractable>().Configure("Yıkık Tapınak (Kuluçka)", "Üç yüz yıldır ilk kez nabız gibi atan yumurtan burada bekliyor!", 0, "Egg", "Kuluçkayı Aç");
            AddLight(new Vector3(0f, 2.8f, 22f), AuraPalette.AuraCyan, 14f, 3.6f);

            // Blacksmith & Crafting Station
            var forge = Spawn("Assets/_Project/Art/Environment/Landmarks/Aura_BlacksmithForge.fbx", "Crafting_Forge", world, new Vector3(9.8f, 0f, 4.5f), -55f);
            if (forge != null) forge.AddComponent<NpcInteractable>().Configure("Kıyıköy Zanaat Tezgâhı", "Demircilik, Simyacılık ve Aşçılık tarifleriyle eşya ve Kabuk Cilası üret!", 0, "Crafting", "Üretim");

            // Dungeon Portal Landmark (opens Dungeon modal with level gates & 4 difficulties!)
            var dngPortal = Spawn("Assets/_Project/Art/Environment/Landmarks/Aura_DungeonPortal.fbx", "Portal_Dungeons", world, new Vector3(17.5f, 0f, -20.5f), -35f, 1.0f);
            if (dngPortal != null)
            {
                dngPortal.AddComponent<NpcInteractable>().Configure("Zindan Kapısı", "Seviye ve zorluk dereceni (Normal / Zor / Kabus / Efsanevi) seçerek zindana gir!", 0, "Dungeon", "Zindanlar");
                AddLight(new Vector3(17.5f, 2.6f, -20.5f), AuraPalette.VoidPurple, 14f, 3.6f);
            }

            // Stylized Trees lining the village
            string treeA = "Assets/_Project/Art/Environment/Foliage/Env_StylizedTree_A.fbx";
            string treeB = "Assets/_Project/Art/Environment/Foliage/Env_StylizedTree_B.fbx";
            foreach (var p in new[] { new Vector3(-30, 0, -2), new Vector3(30, 0, -2), new Vector3(-28, 0, 26), new Vector3(28, 0, 26), new Vector3(-12, 0, 32), new Vector3(12, 0, 32), new Vector3(-34, 0, -22), new Vector3(34, 0, -22) })
                Spawn(((int)p.x % 2 == 0) ? treeA : treeB, "Tree", world, p, p.x * 13f, 1.1f);

            // Story NPCs (all animated rigged fantasy heroes!)
            var npcs = new GameObject("Kabuk_NPCs").transform;
            SpawnNpc($"{CharDir}/Hero_Mage.fbx", "NPC_NineMaro", npcs, new Vector3(3.6f, 0f, 14.5f), -145f, ctrl,
                "Nine Maro", "Evlat! Yumurtanı [K] ile besle ve ısıt. Sonra kuzey sahilindeki Dev Kıskaç'ı alt et!", 0, "Egg", "Konuş");
            SpawnNpc($"{CharDir}/Hero_Blacksmith.fbx", "NPC_Tilo", npcs, new Vector3(-7.0f, 0f, 4.0f), 115f, ctrl,
                "Tilo", "Hoş geldin! Kuluçka besinleri ve ekipmanlar tezgâhta. Adil ticaret garantili!", 0, "Market", "Alışveriş");
            SpawnNpc($"{CharDir}/Hero_Knight.fbx", "NPC_KaptanDera", npcs, new Vector3(5.5f, 0f, -12.0f), -160f, ctrl,
                "Kaptan Dera", "Yoldaşımı Çürüme'de kaybettim. Ama sen sahildeki Dev Kıskaç'ı yenebilirsen sana inanırım.", 0, "", "Konuş");
            SpawnNpc($"{CharDir}/Hero_Assassin.fbx", "NPC_Seren", npcs, new Vector3(-12.5f, 0f, -18.5f), 40f, ctrl,
                "Seren", "Güç zayıfların değil, yumurtasını eğitenlerin olur. Akkor Çölü'nde görüşeceğiz.", 0, "", "Konuş");

            // Wild Boars & Rotten Crabs along coastal hunting ground
            var mobs = new GameObject("Kiyikoy_Mobs").transform;
            SpawnMob($"{KyDir}/Mob_WildBoar.fbx", "Yaban Domuzu", mobs, new Vector3(-14f, 0f, -26f), MonsterKind.RuneGolem, 1);
            SpawnMob($"{KyDir}/Mob_WildBoar.fbx", "Yaban Domuzu", mobs, new Vector3(-20f, 0f, -30f), MonsterKind.RuneGolem, 2);
            SpawnMob($"{KyDir}/Mob_RottenCrab.fbx", "Çürümüş Yengeç", mobs, new Vector3(14f, 0f, -28f), MonsterKind.CrystalElemental, 1);
            SpawnMob($"{KyDir}/Mob_RottenCrab.fbx", "Çürümüş Yengeç", mobs, new Vector3(20f, 0f, -32f), MonsterKind.CrystalElemental, 2);

            // Chapter 1 Boss: DEV KISKAÇ (beach arena — glowing weak spot on its back!)
            var boss = Spawn($"{KyDir}/Boss_DevKiskac.fbx", "Boss_DevKiskac", mobs, new Vector3(0f, 0f, -34f), 0f, 1.0f);
            if (boss != null) boss.AddComponent<DevKiskacBossAI>();
            AddLight(new Vector3(0f, 2.5f, -33f), AuraPalette.VoidPurple, 14f, 3.0f);

            // Player with ALL 5 rigged animated fantasy hero prefabs!
            var pGo = new GameObject("Player"); pGo.tag = "Player"; pGo.transform.position = new Vector3(0f, 0.05f, 8.5f);
            var cc = pGo.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.42f; cc.center = new Vector3(0f, 0.9f, 0f); cc.slopeLimit = 48f;
            var visRoot = new GameObject("VisualRoot").transform; visRoot.SetParent(pGo.transform, false);
            var pc = pGo.AddComponent<PlayerController>();

            var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 4.2f, 15.2f);
            camGo.transform.LookAt(new Vector3(0f, 1.6f, 0f));
            var cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 58f;
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            camGo.AddComponent<AudioListener>();

            pc.ConfigureCameraAndModels(
                cam.transform, visRoot,
                Load($"{CharDir}/Hero_Knight.fbx"),
                Load($"{CharDir}/Hero_Mage.fbx"),
                Load($"{CharDir}/Hero_Blacksmith.fbx"),
                Load($"{CharDir}/Hero_Assassin.fbx"),
                Load($"{CharDir}/Hero_Archer.fbx"),
                ctrl);

            // Floating Egg beside player!
            var fEgg = Spawn($"{KyDir}/Kiyikoy_PulseEgg.fbx", "Floating_KabukEgg", pGo.transform, new Vector3(-0.95f, 1.25f, 0.1f), 0f, 0.55f);
            if (fEgg != null) fEgg.AddComponent<SimpleRotateBob>().bobAmplitude = 0.14f;

            // Attach PDF-faithful KabukYeminiUI
            new GameObject("KabukYeminiUI").AddComponent<KabukYeminiUI>();

            EditorSceneManager.SaveScene(sc, scenePath);
        }

        private static void UpgradeDungeonScene(string scenePath, AnimatorController ctrl)
        {
            if (!System.IO.File.Exists(scenePath)) return;
            var sc = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            // Replace legacy AuraMmoUI with KabukYeminiUI
            var oldUi = GameObject.Find("AuraMmoUI");
            if (oldUi != null) Object.DestroyImmediate(oldUi);
            if (GameObject.Find("KabukYeminiUI") == null)
                new GameObject("KabukYeminiUI").AddComponent<KabukYeminiUI>();

            // Ensure player uses fixed Quaternion animated fantasy hero models
            var playerGo = GameObject.Find("Player");
            if (playerGo != null)
            {
                var pc = playerGo.GetComponent<PlayerController>();
                var visRoot = playerGo.transform.Find("VisualRoot");
                if (pc != null && visRoot != null)
                {
                    pc.ConfigureCameraAndModels(
                        Camera.main != null ? Camera.main.transform : null,
                        visRoot,
                        Load($"{CharDir}/Hero_Knight.fbx"),
                        Load($"{CharDir}/Hero_Mage.fbx"),
                        Load($"{CharDir}/Hero_Blacksmith.fbx"),
                        Load($"{CharDir}/Hero_Assassin.fbx"),
                        Load($"{CharDir}/Hero_Archer.fbx"),
                        ctrl);
                }
            }

            // Ensure safe early-exit portal to Kıyıköy so player is NEVER trapped!
            if (GameObject.Find("Portal_EarlyExit") == null)
            {
                var exit = Spawn("Assets/_Project/Art/Environment/Landmarks/Aura_DungeonPortal.fbx", "Portal_EarlyExit", null, new Vector3(-6.5f, 0f, 15.5f), 25f, 0.85f);
                if (exit != null)
                {
                    exit.AddComponent<DungeonPortalTrigger>().Configure("Kıyıköy'e Dönüş", "03_Kiyikoy");
                    AddLight(new Vector3(-6.5f, 2.2f, 15.5f), AuraPalette.AuraCyan, 10f, 2.8f);
                }
            }

            // Ensure GameSessionBootstrap exists when loaded directly
            if (GameObject.Find("GameSessionBootstrap") == null)
                new GameObject("GameSessionBootstrap").AddComponent<GameSessionBootstrap>();

            EditorSceneManager.MarkSceneDirty(sc);
            EditorSceneManager.SaveScene(sc, scenePath);
        }

        private static void SpawnNpc(string path, string objName, Transform parent, Vector3 pos, float rotY, AnimatorController ctrl, string npcName, string line, int ch, string modal, string role)
        {
            var go = Spawn(path, objName, parent, pos, rotY);
            if (go == null) return;
            var anim = go.GetComponentInChildren<Animator>();
            if (anim != null && ctrl != null) { anim.runtimeAnimatorController = ctrl; anim.applyRootMotion = false; }
            go.AddComponent<NpcInteractable>().Configure(npcName, line, ch, modal, role);
        }

        private static void SpawnMob(string path, string mName, Transform parent, Vector3 pos, MonsterKind kind, int lvl)
        {
            var go = Spawn(path, mName, parent, pos, 0f);
            if (go == null) return;
            go.AddComponent<EnemyAI>().Setup(mName, kind, lvl, false);
        }

        private static GameObject Spawn(string assetPath, string name, Transform parent, Vector3 pos, float rotY = 0f, float scale = 1f)
        {
            var pf = Load(assetPath);
            if (pf == null) { Debug.LogWarning($"[KabukBuilder] Bulunamadı: {assetPath}"); return null; }
            var inst = Object.Instantiate(pf, parent);
            inst.name = name;
            inst.transform.localPosition = pos;
            inst.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            inst.transform.localScale = Vector3.one * scale;
            return inst;
        }

        private static GameObject Load(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path);
        private static Material LoadMat(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{name}.mat");

        private static Material LoadOrCreateMat(string name, Color col, float rough)
        {
            string p = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m != null) return m;
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? GraphicsSettings.currentRenderPipeline.defaultMaterial.shader;
            m = new Material(sh);
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Smoothness", Mathf.Clamp01(1f - rough));
            AssetDatabase.CreateAsset(m, p);
            return m;
        }

        private static GameObject CreatePrim(PrimitiveType pt, string name, Vector3 pos, Vector3 scale, Material mat, Transform parent = null, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(pt);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static void AddLight(Vector3 pos, Color col, float range, float intensity)
        {
            var go = new GameObject("Light");
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = col; l.range = range; l.intensity = intensity;
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/_Project/Art", "Materials");
            if (!AssetDatabase.IsValidFolder(SceneDir)) AssetDatabase.CreateFolder("Assets/_Project", "Scenes");
        }
    }
}
