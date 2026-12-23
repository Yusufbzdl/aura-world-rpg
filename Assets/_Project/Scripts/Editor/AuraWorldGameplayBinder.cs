using AuraWorld.Companion;
using AuraWorld.Dungeon;
using AuraWorld.Player;
using AuraWorld.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AuraWorld.Editor
{
    /// <summary>
    /// Aşama 4 Bağlayıcı:
    /// 02_AuraWorldHub.unity ve 03_DungeonGolem.unity sahnelerine PlayerController,
    /// CharacterController, CompanionAI, FloatingEggVisual (T1/T2/T3), BossGolemAI,
    /// DungeonPortalTrigger, SkySealShrineTrigger ve 6 NpcInteractable bileşenlerini bağlar.
    /// </summary>
    public static class AuraWorldGameplayBinder
    {
        private const string ArtDir = "Assets/_Project/Art";

        [MenuItem("AURA WORLD/Aşama 4 Oynanış Bileşenlerini Bağla")]
        public static void BindAll()
        {
            BindScene("Assets/_Project/Scenes/02_AuraWorldHub.unity", isDungeon: false);
            BindScene("Assets/_Project/Scenes/03_DungeonGolem.unity", isDungeon: true);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameplayBinder] Her iki sahneye tüm oynanış bileşenleri bağlandı.");
        }

        private static void BindScene(string scenePath, bool isDungeon)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            // 1. Player setup
            var playerGo = GameObject.Find("Player");
            if (playerGo != null)
            {
                var cc = playerGo.GetComponent<CharacterController>();
                if (cc == null) cc = playerGo.AddComponent<CharacterController>();
                cc.height = 1.8f;
                cc.radius = 0.4f;
                cc.center = new Vector3(0f, 0.9f, 0f);
                cc.slopeLimit = 48f;

                var pc = playerGo.GetComponent<PlayerController>();
                if (pc == null) pc = playerGo.AddComponent<PlayerController>();

                // VisualRoot container for dynamic class swap
                var visRoot = playerGo.transform.Find("VisualRoot");
                if (visRoot == null)
                {
                    var oldVis = playerGo.transform.Find("Visual_ClassModel");
                    var vrGo = new GameObject("VisualRoot");
                    vrGo.transform.SetParent(playerGo.transform, false);
                    visRoot = vrGo.transform;
                    if (oldVis != null) oldVis.SetParent(visRoot, false);
                }

                var cam = Camera.main != null ? Camera.main.transform : null;
                pc.ConfigureCameraAndModels(
                    cam,
                    visRoot,
                    LoadModel("Characters/KK_Knight.fbx"),
                    LoadModel("Characters/KK_Mage.fbx"),
                    LoadModel("Characters/KK_Barbarian.fbx"),
                    LoadModel("Characters/KK_Rogue.fbx"),
                    LoadModel("Characters/KK_RogueHooded.fbx"));

                // Companion AI
                var compTr = playerGo.transform.Find("Companion_Parrot");
                if (compTr != null)
                {
                    compTr.SetParent(null, true);
                    var compAi = compTr.GetComponent<CompanionAI>();
                    if (compAi == null) compAi = compTr.gameObject.AddComponent<CompanionAI>();
                    compAi.SetPlayer(pc);
                }

                // Floating Aura Egg (T1 / T2 / T3 evolution visuals)
                var eggTr = playerGo.transform.Find("Floating_AuraEgg");
                if (eggTr != null)
                {
                    var eggVis = eggTr.GetComponent<FloatingEggVisual>();
                    if (eggVis == null) eggVis = eggTr.gameObject.AddComponent<FloatingEggVisual>();
                    var existingMr = eggTr.GetComponent<MeshRenderer>();
                    if (existingMr != null) existingMr.enabled = false;

                    var t1 = eggTr.Find("Egg_T1")?.gameObject ?? SpawnChild(eggTr, "Eggs/Aura_Egg_T1.fbx", "Egg_T1");
                    var t2 = eggTr.Find("Egg_T2")?.gameObject ?? SpawnChild(eggTr, "Eggs/Aura_Egg_T2.fbx", "Egg_T2");
                    var t3 = eggTr.Find("Egg_T3")?.gameObject ?? SpawnChild(eggTr, "Eggs/Aura_Egg_T3.fbx", "Egg_T3");
                    if (t1 != null) t1.SetActive(true);
                    if (t2 != null) t2.SetActive(false);
                    if (t3 != null) t3.SetActive(false);
                    eggVis.Configure(t1, t2, t3);
                }
            }

            if (!isDungeon)
            {
                // Portals
                BindPortal("Portal_WhisperCave", "Fısıltı Mağarası (Zindan)", "03_DungeonGolem");
                BindPortal("Portal_AncientTemple", "Antik Golem Tapınağı (Zindan)", "03_DungeonGolem");

                // Sky Seal Shrine
                var shrine = GameObject.Find("Aura_SkySealShrine");
                if (shrine != null && shrine.GetComponent<SkySealShrineTrigger>() == null)
                    shrine.AddComponent<SkySealShrineTrigger>();

                // 6 Story NPCs
                BindNpc("NPC_DemirciUsta", "Demirci Usta", "Hoş geldin Aura Muhafızı! İlk destek kılıcın ve tılsımın örste hazır.", 1);
                BindNpc("NPC_SimyaciElara", "Simyacı Elara", "10 Ay Kristali toplayıp [C] Zanaat ekranında Büyüme İksiri üret.", 0);
                BindNpc("NPC_RehberLyra", "Zindan Rehberi Lyra", "Fısıltı Mağarası'ndaki Kadim Taş Golem'i yenerek zindanı temizle!", 0);
                BindNpc("NPC_NobetciKaptan", "Nöbetçi Kaptan", "Kuzeydeki Gökyüzü Mührü Tapınağı seni bekliyor!", 0);
                BindNpc("NPC_ArsivciOrin", "Arşivci Orin", "Aura Kroniği'ni takip et; son sınav [Elit] Rün Golemi!", 0);
                BindNpc("NPC_TuccarKaan", "Tüccar Kaan", "Dünya Pazarı her zaman açık!", 0);
            }
            else
            {
                // Boss Golem AI
                var boss = GameObject.Find("Boss_AncientStoneGolem");
                if (boss != null)
                {
                    var ai = boss.GetComponent<BossGolemAI>();
                    if (ai == null) ai = boss.AddComponent<BossGolemAI>();
                    ai.SetExitPortalPrefab(LoadModel("Environment/Landmarks/Aura_DungeonPortal.fbx"));
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BindPortal(string objName, string pName, string targetScene)
        {
            var go = GameObject.Find(objName);
            if (go == null) return;
            var trig = go.GetComponent<DungeonPortalTrigger>();
            if (trig == null) trig = go.AddComponent<DungeonPortalTrigger>();
            trig.Configure(pName, targetScene);
        }

        private static void BindNpc(string objName, string npcName, string line, int chapterTrigger)
        {
            var go = GameObject.Find(objName);
            if (go == null) return;
            var npc = go.GetComponent<NpcInteractable>();
            if (npc == null) npc = go.AddComponent<NpcInteractable>();
            npc.Configure(npcName, line, chapterTrigger);
        }

        private static GameObject SpawnChild(Transform parent, string relModelPath, string name)
        {
            var prefab = LoadModel(relModelPath);
            if (prefab == null) return null;
            var inst = Object.Instantiate(prefab, parent);
            inst.name = name;
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            return inst;
        }

        private static GameObject LoadModel(string relPath)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>($"{ArtDir}/{relPath}");
        }
    }
}
