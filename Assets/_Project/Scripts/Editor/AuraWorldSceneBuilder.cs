using System.Collections.Generic;
using AuraWorld.Core;
using AuraWorld.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace AuraWorld.Editor
{
    /// <summary>
    /// Aşama 3 Sahne Üreticisi:
    /// - 02_AuraWorldHub.unity (Başkent Aura Kalesi, Gökyüzü Mührü, 2 Zindan Portalı,
    ///   6 girilebilir köy binası, Aura Gölü, 6 KayKit NPC, TerrainChunkStreamer, DayNight)
    /// - 03_DungeonGolem.unity (Gerçek KayKit zindan arenası, meşaleler, soğuk Volume,
    ///   Boss_AncientStoneGolem)
    /// </summary>
    public static class AuraWorldSceneBuilder
    {
        private const string ArtDir = "Assets/_Project/Art";
        private const string MatDir = "Assets/_Project/Art/Materials";
        private const string SceneDir = "Assets/_Project/Scenes";
        private const string DataDir = "Assets/_Project/Data";

        [MenuItem("AURA WORLD/Aşama 3 Sahnelerini Kur (Hub + Zindan)")]
        public static void BuildAllScenes()
        {
            EnsureFolders();
            var mats = CreateOrUpdateMaterials();

            string hubPath = $"{SceneDir}/02_AuraWorldHub.unity";
            string dungeonPath = $"{SceneDir}/03_DungeonGolem.unity";

            BuildHubScene(hubPath, mats);
            BuildDungeonScene(dungeonPath, mats);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(hubPath, true),
                new EditorBuildSettingsScene(dungeonPath, true),
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SceneBuilder] 02_AuraWorldHub.unity ve 03_DungeonGolem.unity başarıyla oluşturuldu.");
        }

        private class MaterialSet
        {
            public Material Terrain;
            public Material Water;
            public Material Stone;
            public Material StoneDark;
            public Material Dirt;
            public Material Wood;
            public Material Wall;
            public Material Roof;
            public Material WindowGlow;
            public Material ForgeGlow;
        }

        private static MaterialSet CreateOrUpdateMaterials()
        {
            var m = new MaterialSet();

            // Terrain splat shader
            m.Terrain = CreateMat("Mat_TerrainSplat", "AuraWorld/TerrainSplat");
            m.Terrain.SetTexture("_GrassTex", LoadTex("grass/Diffuse"));
            m.Terrain.SetTexture("_DirtTex", LoadTex("dirt/Diffuse"));
            m.Terrain.SetTexture("_RockTex", LoadTex("stone/Diffuse"));
            EditorUtility.SetDirty(m.Terrain);

            // Stylized water shader
            m.Water = CreateMat("Mat_StylizedWater", "AuraWorld/StylizedWater");
            m.Water.SetColor("_ShallowColor", new Color(0.22f, 0.85f, 1.0f, 0.72f));
            m.Water.SetColor("_DeepColor", new Color(0.06f, 0.25f, 0.48f, 0.92f));
            EditorUtility.SetDirty(m.Water);

            m.Stone = CreatePbrMat("Mat_Stone", "stone", new Color(0.92f, 0.93f, 0.96f), 0.25f);
            m.StoneDark = CreatePbrMat("Mat_StoneDark", "stone", new Color(0.45f, 0.48f, 0.56f), 0.20f);
            m.Dirt = CreatePbrMat("Mat_Dirt", "dirt", new Color(0.90f, 0.84f, 0.76f), 0.15f);
            m.Wood = CreatePbrMat("Mat_Wood", "wood", new Color(0.88f, 0.76f, 0.64f), 0.25f);
            m.Wall = CreatePbrMat("Mat_Wall", "wall", new Color(0.96f, 0.93f, 0.88f), 0.18f);
            m.Roof = CreatePbrMat("Mat_Roof", "roof", new Color(0.90f, 0.76f, 0.68f), 0.22f);

            m.WindowGlow = CreateEmissiveMat("Mat_WindowGlow", AuraPalette.SunGold, AuraPalette.SunGold * 1.8f);
            m.ForgeGlow = CreateEmissiveMat("Mat_ForgeGlow", AuraPalette.EmberOrange, AuraPalette.EmberOrange * 2.6f);

            return m;
        }

        private static Material CreateMat(string name, string shaderName)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError($"[SceneBuilder] Shader bulunamadı: {shaderName}");
                shader = GraphicsSettings.currentRenderPipeline.defaultMaterial.shader;
            }
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }
            return mat;
        }

        private static Material CreatePbrMat(string name, string folder, Color tint, float smoothness)
        {
            var mat = CreateMat(name, "Universal Render Pipeline/Lit");
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Smoothness", smoothness);
            var diff = LoadTex($"{folder}/Diffuse");
            var nor = LoadTex($"{folder}/nor_gl");
            if (diff != null) mat.SetTexture("_BaseMap", diff);
            if (nor != null)
            {
                mat.SetTexture("_BumpMap", nor);
                mat.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateEmissiveMat(string name, Color baseCol, Color emissiveCol)
        {
            var mat = CreateMat(name, "Universal Render Pipeline/Lit");
            mat.SetColor("_BaseColor", baseCol);
            mat.SetColor("_EmissionColor", emissiveCol);
            mat.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D LoadTex(string relNoExt)
        {
            foreach (var ext in new[] { ".jpg", ".png" })
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtDir}/Textures/{relNoExt}{ext}");
                if (t != null) return t;
            }
            return null;
        }

        private static GameObject LoadModel(string relPath)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>($"{ArtDir}/{relPath}");
            if (go == null) Debug.LogWarning($"[SceneBuilder] Model bulunamadı: {relPath}");
            return go;
        }

        private static GameObject Spawn(GameObject prefab, string name, Transform parent, Vector3 pos, float rotY = 0f, float scale = 1f)
        {
            if (prefab == null) return null;
            var inst = Object.Instantiate(prefab, parent);
            inst.name = name;
            inst.transform.localPosition = pos;
            inst.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            inst.transform.localScale = Vector3.one * scale;
            return inst;
        }

        private static GameObject AddBox(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, bool withCollider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!withCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject AddDisc(Transform parent, string name, Vector3 pos, float radius, float height, Material mat, bool withCollider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!withCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        // =========================================================================
        // SCENE 1: 02_AuraWorldHub.unity
        // =========================================================================
        private static void BuildHubScene(string scenePath, MaterialSet m)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Bootstrap
            var boot = new GameObject("GameSessionBootstrap");
            boot.AddComponent<GameSessionBootstrap>();

            // Global Volume (URP Post-Processing)
            var hubProfile = GetOrCreateHubProfile();
            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = hubProfile;

            // Sun + Day/Night
            var sunGo = new GameObject("Sun Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = AuraPalette.SunWarmIvory;
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(42f, -38f, 0f);
            var dn = sunGo.AddComponent<DayNightController>();

            // Environment settings
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.416f, 0.643f, 0.910f);
            RenderSettings.ambientEquatorColor = new Color(0.725f, 0.784f, 0.863f);
            RenderSettings.ambientGroundColor = AuraPalette.AmbientGroundWarm;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0042f;
            RenderSettings.fogColor = AuraPalette.SkyDayHorizon;

            // Village root
            var village = new GameObject("Village_AuraCapital").transform;

            // Plaza & roads
            AddDisc(village, "Plaza_Dirt", new Vector3(0f, 0.01f, 0f), 13.0f, 0.05f, m.Dirt, false);
            AddDisc(village, "Plaza_Stone", new Vector3(0f, 0.03f, 0f), 11.4f, 0.05f, m.Stone, false);
            AddBox(village, "Road_North", new Vector3(0f, 0.02f, -24f), new Vector3(4.8f, 0.05f, 34f), m.Stone, false);
            AddBox(village, "Road_South", new Vector3(0f, 0.02f, 20f), new Vector3(4.8f, 0.05f, 26f), m.Stone, false);
            AddBox(village, "Road_West", new Vector3(-22f, 0.02f, 0f), new Vector3(32f, 0.05f, 4.4f), m.Stone, false);
            AddBox(village, "Road_East", new Vector3(22f, 0.02f, 0f), new Vector3(32f, 0.05f, 4.4f), m.Stone, false);

            // Stylized Lake & wooden pier
            AddDisc(village, "AuraLake_Shore", new Vector3(-28f, -0.01f, 22f), 13.5f, 0.05f, m.Dirt, false);
            AddDisc(village, "AuraLake_Water", new Vector3(-28f, 0.08f, 22f), 12.2f, 0.04f, m.Water, false);
            AddBox(village, "Lake_Pier", new Vector3(-16.5f, 0.22f, 22f), new Vector3(7.2f, 0.20f, 2.5f), m.Wood, true);

            // Hero Landmarks (Blender 5.3.1!)
            Spawn(LoadModel("Environment/Landmarks/Aura_CitadelGate.fbx"), "Aura_CitadelGate", village, new Vector3(0f, 0f, -48f), 0f, 1.0f);
            var shrine = Spawn(LoadModel("Environment/Landmarks/Aura_SkySealShrine.fbx"), "Aura_SkySealShrine", village, new Vector3(0f, 0f, -38f), 0f, 1.0f);
            if (shrine != null) shrine.AddComponent<SimpleRotateBob>().bobAmplitude = 0f;

            var portal1 = Spawn(LoadModel("Environment/Landmarks/Aura_DungeonPortal.fbx"), "Portal_WhisperCave", village, new Vector3(22f, 0f, -32f), -25f, 1.0f);
            var portal2 = Spawn(LoadModel("Environment/Landmarks/Aura_DungeonPortal.fbx"), "Portal_AncientTemple", village, new Vector3(-28f, 0f, -26f), 32f, 1.0f);
            AddPointLight(portal1, AuraPalette.VoidPurple, 10f, 3.0f, new Vector3(0f, 2.3f, 0f));
            AddPointLight(portal2, AuraPalette.VoidPurple, 10f, 3.0f, new Vector3(0f, 2.3f, 0f));

            // Street lanterns
            var lanternModel = LoadModel("Environment/Props/Prop_Lantern.fbx");
            foreach (var lp in new[] { new Vector3(-4.2f, 0, -9.5f), new Vector3(4.2f, 0, -9.5f), new Vector3(-4.2f, 0, 9.5f), new Vector3(4.2f, 0, 9.5f) })
            {
                var post = AddDisc(village, "LampPost", lp + new Vector3(0, 1.6f, 0), 0.10f, 3.2f, m.Wood, true);
                var ln = Spawn(lanternModel, "Lantern", village, lp + new Vector3(0, 3.2f, 0), 0f, 1.25f);
                AddPointLight(ln ?? post, AuraPalette.SunGold, 9f, 2.2f, new Vector3(0, 0.2f, 0));
            }

            // Campfire & plaza props
            var firePit = Spawn(LoadModel("Environment/Props/Prop_FirePit.fbx"), "Plaza_FirePit", village, new Vector3(6.5f, 0.05f, 6.2f), 0f, 1.15f);
            AddPointLight(firePit, AuraPalette.EmberOrange, 11f, 3.4f, new Vector3(0f, 0.85f, 0f));
            Spawn(LoadModel("Environment/Props/Prop_TreasureChest.fbx"), "Plaza_Chest", village, new Vector3(-7.4f, 0.05f, 6.4f), 35f, 1.0f);
            Spawn(LoadModel("Environment/Props/Prop_Barrel.fbx"), "Plaza_Barrel_A", village, new Vector3(-8.8f, 0.05f, 5.2f), 12f, 1.0f);
            Spawn(LoadModel("Environment/Props/Prop_Crate.fbx"), "Plaza_Crate_A", village, new Vector3(-9.6f, 0.05f, 6.4f), -18f, 1.0f);

            // 6 Enterable Village Houses
            BuildHouse(village, "House_Blacksmith", new Vector3(-14f, 0f, -16f), m, true, false);
            BuildHouse(village, "House_Alchemist", new Vector3(14f, 0f, -16f), m, false, true);
            BuildHouse(village, "House_Inn", new Vector3(15f, 0f, 22f), m, false, false);
            BuildHouse(village, "House_GuardWest", new Vector3(-16f, 0f, -30f), m, false, false);
            BuildHouse(village, "House_CottageEast", new Vector3(24f, 0f, 10f), m, false, false);
            BuildHouse(village, "House_CottageWest", new Vector3(-26f, 0f, -10f), m, false, false);

            // 6 Story NPCs (all KayKit!)
            var npcs = new GameObject("Story_NPCs").transform;
            Spawn(LoadModel("Characters/KK_Barbarian.fbx"), "NPC_DemirciUsta", npcs, new Vector3(-11.5f, 0f, -13.5f), 35f);
            Spawn(LoadModel("Characters/KK_Mage.fbx"), "NPC_SimyaciElara", npcs, new Vector3(12.2f, 0f, -13.5f), -30f);
            Spawn(LoadModel("Characters/KK_RogueHooded.fbx"), "NPC_RehberLyra", npcs, new Vector3(5.0f, 0f, -13.0f), -20f);
            Spawn(LoadModel("Characters/KK_Knight.fbx"), "NPC_NobetciKaptan", npcs, new Vector3(-14.0f, 0f, -26.0f), 15f);
            Spawn(LoadModel("Characters/KK_Mage.fbx"), "NPC_ArsivciOrin", npcs, new Vector3(6.5f, 0f, 2.2f), -45f);
            Spawn(LoadModel("Characters/KK_Rogue.fbx"), "NPC_TuccarKaan", npcs, new Vector3(-5.0f, 0f, 2.8f), 42f);

            // Player, Floating Aura Egg & Companion
            var playerGo = new GameObject("Player");
            playerGo.tag = "Player";
            playerGo.transform.position = new Vector3(0f, 0f, 5.5f);
            Spawn(LoadModel("Characters/KK_Knight.fbx"), "Visual_ClassModel", playerGo.transform, Vector3.zero, 180f);
            var egg = Spawn(LoadModel("Eggs/Aura_Egg_T1.fbx"), "Floating_AuraEgg", playerGo.transform, new Vector3(-0.9f, 1.35f, 0.25f), 0f, 0.9f);
            if (egg != null) egg.AddComponent<SimpleRotateBob>();
            var comp = Spawn(LoadModel("Characters/Companion_Parrot.fbx"), "Companion_Parrot", playerGo.transform, new Vector3(1.1f, 1.75f, 0.2f), 180f, 0.015f);
            if (comp != null) comp.AddComponent<SimpleRotateBob>().bobAmplitude = 0.16f;

            // Main Camera (over-the-shoulder scenic framing)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 4.6f, 12.8f);
            camGo.transform.LookAt(new Vector3(0f, 2.2f, -12f));
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 58f;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.volumeLayerMask = 1;
            camGo.AddComponent<AudioListener>();

            // Infinite Terrain Chunk Streamer
            var streamerGo = new GameObject("TerrainChunkStreamer");
            var streamer = streamerGo.AddComponent<TerrainChunkStreamer>();
            streamer.Configure(
                playerGo.transform,
                m.Terrain,
                LoadModel("Environment/Foliage/Env_StylizedTree_A.fbx"),
                LoadModel("Environment/Foliage/Env_StylizedTree_B.fbx"),
                LoadModel("Environment/Props/Prop_Boulder.fbx"),
                LoadModel("Environment/Props/Prop_Fern.fbx"),
                LoadModel("Environment/Props/Prop_MoonCrystal.fbx"),
                LoadModel("Creatures/Creature_RuneGolem.fbx"),
                LoadModel("Creatures/Creature_CrystalElemental.fbx"));

            // Reference warning suppressor for dn
            if (dn != null) EditorUtility.SetDirty(dn);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BuildHouse(Transform parent, string name, Vector3 pos, MaterialSet m, bool isBlacksmith, bool isAlchemist)
        {
            var h = new GameObject(name).transform;
            h.SetParent(parent, false);
            h.localPosition = pos;

            float w = 8.4f, d = 7.0f, wallH = 3.2f, t = 0.35f;
            AddBox(h, "Foundation", new Vector3(0, 0.08f, 0), new Vector3(w + 0.5f, 0.16f, d + 0.5f), m.StoneDark, true);
            AddBox(h, "Floor", new Vector3(0, 0.18f, 0), new Vector3(w, 0.08f, d), m.Wood, true);
            AddBox(h, "WallBack", new Vector3(0, wallH * 0.5f, -d * 0.5f), new Vector3(w, wallH, t), m.Wall, true);
            AddBox(h, "WallLeft", new Vector3(-w * 0.5f, wallH * 0.5f, 0), new Vector3(t, wallH, d), m.Wall, true);
            AddBox(h, "WallRight", new Vector3(w * 0.5f, wallH * 0.5f, 0), new Vector3(t, wallH, d), m.Wall, true);

            // Front doorway (open 1.8m walkable gap)
            float sideW = (w - 1.8f) * 0.5f;
            AddBox(h, "WallFrontL", new Vector3(-w * 0.5f + sideW * 0.5f, wallH * 0.5f, d * 0.5f), new Vector3(sideW, wallH, t), m.Wall, true);
            AddBox(h, "WallFrontR", new Vector3(w * 0.5f - sideW * 0.5f, wallH * 0.5f, d * 0.5f), new Vector3(sideW, wallH, t), m.Wall, true);
            AddBox(h, "WallFrontTop", new Vector3(0, 2.7f, d * 0.5f), new Vector3(1.8f, 1.0f, t), m.Wall, true);

            // Glowing side windows
            AddBox(h, "WindowL", new Vector3(-w * 0.5f - 0.05f, 1.7f, 0), new Vector3(0.1f, 0.95f, 1.1f), m.WindowGlow, false);
            AddBox(h, "WindowR", new Vector3(w * 0.5f + 0.05f, 1.7f, 0), new Vector3(0.1f, 0.95f, 1.1f), m.WindowGlow, false);

            // Timber corner posts & flat ceiling/roof cap
            foreach (float cx in new[] { -w * 0.5f, w * 0.5f })
                foreach (float cz in new[] { -d * 0.5f, d * 0.5f })
                    AddBox(h, "Beam", new Vector3(cx, wallH * 0.5f, cz), new Vector3(0.42f, wallH + 0.1f, 0.42f), m.Wood, false);

            Material roofMat = isAlchemist ? m.StoneDark : m.Roof;
            AddBox(h, "RoofBase", new Vector3(0, wallH + 0.15f, 0), new Vector3(w + 0.9f, 0.3f, d + 0.9f), roofMat, true);
            AddBox(h, "RoofRidge", new Vector3(0, wallH + 0.95f, 0), new Vector3(w + 0.2f, 1.35f, d * 0.56f), roofMat, false);
            AddBox(h, "Chimney", new Vector3(w * 0.26f, wallH + 1.45f, -d * 0.22f), new Vector3(0.75f, 1.6f, 0.75f), m.StoneDark, false);

            // Interior props
            if (isBlacksmith)
            {
                AddBox(h, "Forge", new Vector3(-2.4f, 0.75f, -2.0f), new Vector3(1.8f, 1.3f, 1.3f), m.StoneDark, true);
                AddBox(h, "ForgeFire", new Vector3(-2.4f, 1.45f, -2.0f), new Vector3(0.95f, 0.22f, 0.85f), m.ForgeGlow, false);
                AddPointLight(h.gameObject, AuraPalette.EmberOrange, 8f, 2.8f, new Vector3(-2.2f, 1.9f, -1.8f));
                Spawn(LoadModel("Environment/Props/Prop_Table.fbx"), "Table", h, new Vector3(2.4f, 0.22f, -2.0f));
                Spawn(LoadModel("Environment/Props/Prop_KiteShield.fbx"), "Shield", h, new Vector3(0f, 1.9f, -d * 0.5f + 0.25f));
            }
            else if (isAlchemist)
            {
                Spawn(LoadModel("Environment/Props/Prop_Table.fbx"), "Table", h, new Vector3(0f, 0.22f, -1.5f));
                Spawn(LoadModel("Environment/Props/Prop_Bookshelf.fbx"), "Bookshelf", h, new Vector3(-2.6f, 0.22f, -2.6f));
                Spawn(LoadModel("Environment/Props/Prop_MoonCrystal.fbx"), "AlchCrystal", h, new Vector3(0f, 1.0f, -1.5f), 0f, 0.45f);
                AddPointLight(h.gameObject, AuraPalette.AuraCyan, 8f, 2.4f, new Vector3(0f, 2.2f, -1.0f));
            }
            else
            {
                Spawn(LoadModel("Environment/Props/Prop_Table.fbx"), "Table", h, new Vector3(1.8f, 0.22f, -1.4f));
                Spawn(LoadModel("Environment/Props/Prop_Chair.fbx"), "Chair", h, new Vector3(1.8f, 0.22f, -0.2f), 180f);
                Spawn(LoadModel("Environment/Props/Prop_Barrel.fbx"), "Barrel", h, new Vector3(-2.8f, 0.22f, -2.0f));
            }
        }

        // =========================================================================
        // SCENE 2: 03_DungeonGolem.unity
        // =========================================================================
        private static void BuildDungeonScene(string scenePath, MaterialSet m)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Cold Dungeon Volume
            var dungeonProfile = GetOrCreateDungeonProfile();
            var volGo = new GameObject("Dungeon Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = dungeonProfile;

            // Cool directional moonlight + dark dungeon ambient
            var lightGo = new GameObject("Dungeon Key Light");
            var dir = lightGo.AddComponent<Light>();
            dir.type = LightType.Directional;
            dir.color = new Color(0.65f, 0.78f, 1.0f);
            dir.intensity = 0.85f;
            dir.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = AuraPalette.DungeonAmbient;
            RenderSettings.ambientEquatorColor = new Color(0.18f, 0.22f, 0.34f);
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.09f, 0.14f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.018f;
            RenderSettings.fogColor = AuraPalette.ObsidianNight;

            // Real KayKit modular dungeon arena (40x40m)
            var arena = new GameObject("KayKit_DungeonArena").transform;
            var floorLarge = LoadModel("Environment/Dungeon/Dungeon_FloorLarge.fbx");
            var floorRocks = LoadModel("Environment/Dungeon/Dungeon_FloorRocks.fbx");
            var wall = LoadModel("Environment/Dungeon/Dungeon_Wall.fbx");
            var wallArch = LoadModel("Environment/Dungeon/Dungeon_WallArched.fbx");
            var pillar = LoadModel("Environment/Dungeon/Dungeon_Pillar.fbx");
            var torch = LoadModel("Environment/Dungeon/Dungeon_TorchLit.fbx");
            var chest = LoadModel("Environment/Dungeon/Dungeon_ChestGold.fbx");
            var barrel = LoadModel("Environment/Dungeon/Dungeon_Barrel.fbx");
            var banner = LoadModel("Environment/Dungeon/Dungeon_BannerBlue.fbx");

            // Solid invisible collider base for rock-solid walking
            AddBox(arena, "ArenaFloor_Collider", new Vector3(0f, -0.25f, 0f), new Vector3(44f, 0.5f, 44f), m.StoneDark, true);

            for (int gx = -5; gx <= 5; gx++)
            {
                for (int gz = -5; gz <= 5; gz++)
                {
                    var tile = ((gx + gz) % 4 == 0) ? floorRocks : floorLarge;
                    Spawn(tile, $"Floor_{gx}_{gz}", arena, new Vector3(gx * 4f, 0f, gz * 4f));
                }
            }

            // Perimeter walls
            for (int i = -5; i <= 5; i++)
            {
                float off = i * 4f;
                var ws = (i % 2 == 0) ? wallArch : wall;
                Spawn(ws, $"WallN_{i}", arena, new Vector3(off, 0f, -20f), 0f);
                Spawn(ws, $"WallS_{i}", arena, new Vector3(off, 0f, 20f), 180f);
                Spawn(ws, $"WallW_{i}", arena, new Vector3(-20f, 0f, off), 90f);
                Spawn(ws, $"WallE_{i}", arena, new Vector3(20f, 0f, off), -90f);
            }

            // Pillars with warm glowing torches (strong warm-vs-cool contrast!)
            Vector3[] pillars =
            {
                new Vector3(-12, 0, -12), new Vector3(12, 0, -12),
                new Vector3(-12, 0, 0),   new Vector3(12, 0, 0),
                new Vector3(-12, 0, 12),  new Vector3(12, 0, 12)
            };
            foreach (var p in pillars)
            {
                Spawn(pillar, "Pillar", arena, p, 0f, 1.25f);
                var tr = Spawn(torch, "Torch", arena, p + new Vector3(0f, 2.5f, 0.72f), 0f, 1.25f);
                AddPointLight(tr, AuraPalette.EmberOrange, 14f, 4.0f, new Vector3(0f, 0.4f, 0.1f));
            }

            Spawn(chest, "BossReward_Chest", arena, new Vector3(0f, 0f, -16.5f), 0f, 1.35f);
            Spawn(banner, "Banner_L", arena, new Vector3(-4f, 2.8f, -19.2f), 0f, 1.2f);
            Spawn(banner, "Banner_R", arena, new Vector3(4f, 2.8f, -19.2f), 0f, 1.2f);
            Spawn(barrel, "Barrel_L", arena, new Vector3(-16f, 0f, 16f), 25f, 1.2f);
            Spawn(barrel, "Barrel_R", arena, new Vector3(16f, 0f, 16f), -18f, 1.2f);

            // Hero Boss: Ancient Stone Golem (Blender 5.3.1!)
            var boss = Spawn(LoadModel("Creatures/Boss_AncientStoneGolem.fbx"), "Boss_AncientStoneGolem", arena, new Vector3(0f, 0f, -8f), 0f, 1.0f);
            AddPointLight(boss, AuraPalette.AuraCyan, 12f, 3.8f, new Vector3(0f, 3.0f, 1.5f));

            // Player + Companion
            var playerGo = new GameObject("Player");
            playerGo.tag = "Player";
            playerGo.transform.position = new Vector3(0f, 0f, 11f);
            Spawn(LoadModel("Characters/KK_Knight.fbx"), "Visual_ClassModel", playerGo.transform, Vector3.zero, 180f);
            var comp = Spawn(LoadModel("Characters/Companion_Parrot.fbx"), "Companion_Parrot", playerGo.transform, new Vector3(1.1f, 1.75f, 0.2f), 180f, 0.015f);
            if (comp != null) comp.AddComponent<SimpleRotateBob>().bobAmplitude = 0.16f;

            // Main Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 5.2f, 17.5f);
            camGo.transform.LookAt(new Vector3(0f, 2.6f, -8f));
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 58f;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.volumeLayerMask = 1;
            camGo.AddComponent<AudioListener>();

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void AddPointLight(GameObject host, Color color, float range, float intensity, Vector3 localOffset)
        {
            if (host == null) return;
            var go = new GameObject("Light");
            go.transform.SetParent(host.transform, false);
            go.transform.localPosition = localOffset;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
        }

        private static VolumeProfile GetOrCreateHubProfile()
        {
            string path = $"{DataDir}/AuraWorldGlobalVolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            ConfigureToneBloomVignette(profile, bloomIntensity: 0.35f, bloomThreshold: 1.05f, vignette: 0.22f, sat: 8f, contrast: 6f);
            return profile;
        }

        private static VolumeProfile GetOrCreateDungeonProfile()
        {
            string path = $"{DataDir}/AuraWorldDungeonVolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            ConfigureToneBloomVignette(profile, bloomIntensity: 0.55f, bloomThreshold: 0.90f, vignette: 0.32f, sat: 4f, contrast: 12f);
            return profile;
        }

        private static void ConfigureToneBloomVignette(VolumeProfile profile, float bloomIntensity, float bloomThreshold, float vignette, float sat, float contrast)
        {
            if (!profile.TryGet<Tonemapping>(out var tm)) tm = profile.Add<Tonemapping>(true);
            tm.mode.overrideState = true;
            tm.mode.value = TonemappingMode.ACES;

            if (!profile.TryGet<Bloom>(out var bl)) bl = profile.Add<Bloom>(true);
            bl.intensity.overrideState = true;
            bl.intensity.value = bloomIntensity;
            bl.threshold.overrideState = true;
            bl.threshold.value = bloomThreshold;
            bl.scatter.overrideState = true;
            bl.scatter.value = 0.65f;

            if (!profile.TryGet<Vignette>(out var vg)) vg = profile.Add<Vignette>(true);
            vg.intensity.overrideState = true;
            vg.intensity.value = vignette;
            vg.smoothness.overrideState = true;
            vg.smoothness.value = 0.40f;

            if (!profile.TryGet<ColorAdjustments>(out var ca)) ca = profile.Add<ColorAdjustments>(true);
            ca.saturation.overrideState = true;
            ca.saturation.value = sat;
            ca.contrast.overrideState = true;
            ca.contrast.value = contrast;

            EditorUtility.SetDirty(profile);
        }

        private static void EnsureFolders()
        {
            foreach (var f in new[] { MatDir, SceneDir, DataDir })
            {
                if (AssetDatabase.IsValidFolder(f)) continue;
                var parts = f.Split('/');
                string curr = parts[0];
                for (int i = 1; i < parts.Length; i++)
                {
                    string next = curr + "/" + parts[i];
                    if (!AssetDatabase.IsValidFolder(next))
                        AssetDatabase.CreateFolder(curr, parts[i]);
                    curr = next;
                }
            }
        }
    }
}
