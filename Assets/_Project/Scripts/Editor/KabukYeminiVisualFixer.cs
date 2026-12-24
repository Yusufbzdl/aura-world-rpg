using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AuraWorld.Editor
{
    /// <summary>
    /// KABUK YEMİNİ Görsel & Materyal Onarıcı:
    /// Blender 5.3.1 FBX'lerinden beyaz/eksik gelen tüm alt materyalleri
    /// gerçek Poly Haven PBR dokuları + normal map + canlı yüksek-fantazi renkli
    /// URP Lit materyallere bağlar ve patlayan beyaz ışık/sisi dengeler.
    /// </summary>
    public static class KabukYeminiVisualFixer
    {
        private const string MatRoot = "Assets/_Project/Art/Materials/KabukPBR";
        private const string TexRoot = "Assets/_Project/Art/Textures";

        [MenuItem("KABUK YEMİNİ/Tüm Renkleri ve Grafikleri Düzelt")]
        public static void ApplyAll()
        {
            EnsureFolder(MatRoot);
            var lib = BuildMaterialLibrary();

            // 1. Update scene-level environment materials with real Poly Haven PBR textures!
            UpdateEnvMat("Assets/_Project/Art/Materials/Mat_KyGrass.mat", "grass", new Color(0.84f, 0.98f, 0.68f), 0.14f, new Vector2(28, 28));
            UpdateEnvMat("Assets/_Project/Art/Materials/Mat_KySand.mat", "dirt", new Color(1.00f, 0.88f, 0.64f), 0.12f, new Vector2(18, 5));
            UpdateEnvMat("Assets/_Project/Art/Materials/Mat_KyStonePlaza.mat", "stone", new Color(0.95f, 0.90f, 0.80f), 0.20f, new Vector2(5, 5));
            UpdateEnvMat("Assets/_Project/Art/Materials/Mat_KyWood.mat", "wood", new Color(0.82f, 0.62f, 0.40f), 0.24f, new Vector2(2, 6));
            UpdateEnvMat("Assets/_Project/Art/Materials/Mat_KyMarble.mat", "stone", new Color(0.90f, 0.88f, 0.84f), 0.38f, new Vector2(2, 2));

            var waterMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Mat_StylizedWater.mat");
            if (waterMat != null)
            {
                waterMat.SetColor("_ShallowColor", new Color(0.10f, 0.78f, 0.94f, 0.86f));
                waterMat.SetColor("_DeepColor", new Color(0.03f, 0.28f, 0.56f, 0.96f));
                EditorUtility.SetDirty(waterMat);
            }

            // 2. Tune Global Volume Profile so colors are RICH and NEVER blown out white!
            TuneVolumeProfile("Assets/_Project/Data/AuraWorldGlobalVolumeProfile.asset");

            // 3. Remap every FBX prefab in KabukYemini, Characters, Environment so runtime spawns ALWAYS have colors!
            RemapAllFbxInFolder("Assets/_Project/Art/KabukYemini", lib);
            RemapAllFbxInFolder("Assets/_Project/Art/Characters", lib);
            RemapAllFbxInFolder("Assets/_Project/Art/Environment", lib);

            // 4. Directly paint every scene renderer + balance scene lighting!
            string[] scenes =
            {
                "Assets/_Project/Scenes/01_Login.unity",
                "Assets/_Project/Scenes/02_CharacterCreate.unity",
                "Assets/_Project/Scenes/03_Kiyikoy.unity",
                "Assets/_Project/Scenes/03_DungeonGolem.unity"
            };
            foreach (var sp in scenes)
            {
                if (File.Exists(sp)) FixSceneVisuals(sp, lib);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[VisualFixer] Tüm PBR materyaller, karakter renkleri ve sahne ışıkları başarıyla güncellendi!");
        }

        public static void VerifyAndFixAllScenesOnly()
        {
            var lib = BuildMaterialLibrary();
            string[] scenes =
            {
                "Assets/_Project/Scenes/01_Login.unity",
                "Assets/_Project/Scenes/02_CharacterCreate.unity",
                "Assets/_Project/Scenes/03_Kiyikoy.unity",
                "Assets/_Project/Scenes/03_DungeonGolem.unity"
            };
            foreach (var sp in scenes)
            {
                if (File.Exists(sp)) FixSceneVisuals(sp, lib);
            }
            AssetDatabase.SaveAssets();
        }

        private static Dictionary<string, Material> BuildMaterialLibrary()
        {
            var lib = new Dictionary<string, Material>();

            // Coastal Houses (warm cream walls, rich granite base, oak beams, terracotta & turquoise roofs!)
            lib["KK_WhiteStone"] = MakePbr("KK_WhiteStone", "wall", new Color(0.92f, 0.85f, 0.74f), 0.16f, 0.0f, new Vector2(2, 2));
            lib["KK_BaseStone"] = MakePbr("KK_BaseStone", "stone", new Color(0.54f, 0.54f, 0.56f), 0.20f, 0.0f, new Vector2(2, 1));
            lib["KK_Timber"] = MakePbr("KK_Timber", "wood", new Color(0.46f, 0.28f, 0.14f), 0.24f, 0.0f, new Vector2(2, 2));
            lib["KK_Roof"] = MakePbr("KK_Roof", "roof", new Color(0.84f, 0.34f, 0.20f), 0.28f, 0.0f, new Vector2(3, 3));
            lib["KK_RoofBlue"] = MakePbr("KK_RoofBlue", "roof", new Color(0.14f, 0.56f, 0.68f), 0.34f, 0.05f, new Vector2(3, 3));
            lib["KK_Door"] = MakePbr("KK_Door", "wood", new Color(0.14f, 0.48f, 0.60f), 0.32f, 0.05f);
            lib["KK_WinGlow"] = MakeEmissive("KK_WinGlow", new Color(1.0f, 0.80f, 0.34f), new Color(1.0f, 0.68f, 0.20f) * 2.1f);
            lib["KK_Flower"] = MakeSolid("KK_Flower", new Color(0.96f, 0.30f, 0.46f), 0.25f);
            lib["KK_Leaf"] = MakeSolid("KK_Leaf", new Color(0.20f, 0.62f, 0.26f), 0.22f);

            // Tilo Hatchery Shop
            lib["T_Wood"] = MakePbr("T_Wood", "wood", new Color(0.56f, 0.34f, 0.16f), 0.26f);
            lib["T_DarkWood"] = MakePbr("T_DarkWood", "wood", new Color(0.30f, 0.18f, 0.09f), 0.28f);
            lib["T_Teal"] = MakeSolid("T_Teal", new Color(0.08f, 0.54f, 0.66f), 0.24f);
            lib["T_Cream"] = MakeSolid("T_Cream", new Color(0.92f, 0.84f, 0.66f), 0.22f);
            lib["T_Gold"] = MakeSolid("T_Gold", new Color(0.94f, 0.72f, 0.22f), 0.72f, 0.88f);
            lib["T_Lantern"] = MakeEmissive("T_Lantern", new Color(1.0f, 0.82f, 0.32f), new Color(1.0f, 0.70f, 0.18f) * 2.6f);
            lib["T_Straw"] = MakeSolid("T_Straw", new Color(0.84f, 0.64f, 0.26f), 0.12f);
            lib["T_EggCyan"] = MakeEmissive("T_EggCyan", new Color(0.18f, 0.84f, 1.0f), new Color(0.18f, 0.84f, 1.0f) * 1.6f);
            lib["T_EggFire"] = MakeEmissive("T_EggFire", new Color(1.0f, 0.42f, 0.12f), new Color(1.0f, 0.42f, 0.12f) * 1.6f);
            lib["T_EggVoid"] = MakeEmissive("T_EggVoid", new Color(0.72f, 0.30f, 1.0f), new Color(0.72f, 0.30f, 1.0f) * 1.6f);

            // Ruined Temple & Pulse Egg
            lib["RT_Stone"] = MakePbr("RT_Stone", "stone", new Color(0.56f, 0.56f, 0.60f), 0.22f, 0.0f, new Vector2(2, 2));
            lib["RT_Moss"] = MakePbr("RT_Moss", "grass", new Color(0.28f, 0.54f, 0.30f), 0.15f);
            lib["RT_Gold"] = lib["T_Gold"];
            lib["RT_Rune"] = MakeEmissive("RT_Rune", new Color(0.18f, 0.86f, 1.0f), new Color(0.18f, 0.86f, 1.0f) * 2.4f);
            lib["PE_Shell"] = MakeSolid("PE_Shell", new Color(0.88f, 0.82f, 0.72f), 0.48f, 0.08f);
            lib["PE_Vein"] = MakeEmissive("PE_Vein", new Color(0.20f, 0.86f, 1.0f), new Color(0.20f, 0.86f, 1.0f) * 2.8f);
            lib["PE_Gold"] = lib["T_Gold"];

            // Forge & Altar & Landmarks
            lib["Forge_Stone"] = MakePbr("Forge_Stone", "stone", new Color(0.36f, 0.36f, 0.40f), 0.20f);
            lib["Forge_DarkStone"] = MakePbr("Forge_DarkStone", "stone", new Color(0.20f, 0.20f, 0.24f), 0.22f);
            lib["Forge_Iron"] = MakeSolid("Forge_Iron", new Color(0.22f, 0.24f, 0.28f), 0.62f, 0.86f);
            lib["Forge_Wood"] = lib["T_Wood"];
            lib["Forge_Embers"] = MakeEmissive("Forge_Embers", new Color(1.0f, 0.36f, 0.06f), new Color(1.0f, 0.34f, 0.05f) * 3.4f);
            lib["Forge_Water"] = MakeSolid("Forge_Water", new Color(0.12f, 0.62f, 0.88f), 0.88f);

            // Monsters & Dev Kıskaç Boss
            lib["WB_Fur"] = MakeSolid("WB_Fur", new Color(0.42f, 0.24f, 0.14f), 0.18f);
            lib["WB_Dark"] = MakeSolid("WB_Dark", new Color(0.18f, 0.12f, 0.08f), 0.22f);
            lib["WB_Tusk"] = MakeSolid("WB_Tusk", new Color(0.92f, 0.86f, 0.70f), 0.45f);
            lib["WB_Eye"] = MakeEmissive("WB_Eye", new Color(1.0f, 0.38f, 0.10f), new Color(1.0f, 0.32f, 0.08f) * 2.5f);
            lib["Cr_Shell"] = MakeSolid("Cr_Shell", new Color(0.44f, 0.16f, 0.32f), 0.56f, 0.22f);
            lib["Cr_Claw"] = MakeSolid("Cr_Claw", new Color(0.76f, 0.22f, 0.18f), 0.52f, 0.24f);
            lib["Cr_Decay"] = MakeEmissive("Cr_Decay", new Color(0.76f, 0.28f, 1.0f), new Color(0.76f, 0.28f, 1.0f) * 2.8f);
            lib["Cr_WeakBack"] = MakeEmissive("Cr_WeakBack", new Color(0.18f, 0.92f, 1.0f), new Color(0.18f, 0.92f, 1.0f) * 3.2f);

            // Heroes
            lib["Hero_Cape"] = MakeSolid("Hero_Cape", new Color(0.14f, 0.30f, 0.72f), 0.22f);
            lib["Hero_Pauldron"] = MakeSolid("Hero_Pauldron", new Color(0.72f, 0.76f, 0.84f), 0.68f, 0.86f);
            lib["Hero_WizHat"] = MakeSolid("Hero_WizHat", new Color(0.22f, 0.18f, 0.58f), 0.28f);
            lib["Hero_WizTrim"] = lib["T_Gold"];
            lib["Hero_Crest"] = lib["T_Gold"];
            lib["Vanguard_VisorMat"] = MakeEmissive("Vanguard_VisorMat", new Color(0.22f, 0.84f, 1.0f), new Color(0.22f, 0.84f, 1.0f) * 2.0f);
            lib["VanguardBodyMat"] = MakePbr("VanguardBodyMat", "stone", new Color(0.32f, 0.42f, 0.62f), 0.46f, 0.52f);

            // Trees & Props fallback
            lib["Tree_Bark"] = MakePbr("Tree_Bark", "bark", new Color(0.56f, 0.40f, 0.26f), 0.15f);
            lib["Tree_Leaf"] = MakeSolid("Tree_Leaf", new Color(0.20f, 0.58f, 0.24f), 0.20f);
            lib["Portal_Glow"] = MakeEmissive("Portal_Glow", new Color(0.66f, 0.26f, 1.0f), new Color(0.66f, 0.26f, 1.0f) * 3.0f);

            // Per-class Hero body tint materials
            lib["HeroBody_Knight"] = MakeSolid("HeroBody_Knight", new Color(0.30f, 0.46f, 0.74f), 0.58f, 0.62f);
            lib["HeroBody_Mage"] = MakeSolid("HeroBody_Mage", new Color(0.42f, 0.24f, 0.68f), 0.34f, 0.20f);
            lib["HeroBody_Archer"] = MakeSolid("HeroBody_Archer", new Color(0.22f, 0.50f, 0.28f), 0.28f, 0.12f);
            lib["HeroBody_Assassin"] = MakeSolid("HeroBody_Assassin", new Color(0.18f, 0.16f, 0.24f), 0.44f, 0.32f);
            lib["HeroBody_Blacksmith"] = MakeSolid("HeroBody_Blacksmith", new Color(0.58f, 0.34f, 0.20f), 0.38f, 0.42f);

            lib["HeroCape_Knight"] = MakeSolid("HeroCape_Knight", new Color(0.12f, 0.28f, 0.74f), 0.22f);
            lib["HeroCape_Mage"] = MakeSolid("HeroCape_Mage", new Color(0.38f, 0.18f, 0.68f), 0.22f);
            lib["HeroCape_Archer"] = MakeSolid("HeroCape_Archer", new Color(0.14f, 0.44f, 0.24f), 0.22f);
            lib["HeroCape_Assassin"] = MakeSolid("HeroCape_Assassin", new Color(0.62f, 0.10f, 0.16f), 0.22f);

            // Weapons (KayKit fantasy tones)
            lib["KK_WeaponSteel"] = MakeSolid("KK_WeaponSteel", new Color(0.74f, 0.78f, 0.86f), 0.68f, 0.88f);
            lib["KK_WeaponWood"] = lib["T_Wood"];

            return lib;
        }

        private static void RemapAllFbxInFolder(string folder, Dictionary<string, Material> lib)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return;
            var guids = AssetDatabase.FindAssets("t:Model", new[] { folder });
            int count = 0;

            foreach (var g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                if (!path.ToLowerInvariant().EndsWith(".fbx")) continue;

                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null) continue;

                var assets = AssetDatabase.LoadAllAssetsAtPath(path);
                bool changed = false;
                bool isHouseB = path.Contains("House_B");
                string heroTag = path.Contains("Hero_Mage") ? "Mage"
                    : path.Contains("Hero_Archer") ? "Archer"
                    : path.Contains("Hero_Assassin") ? "Assassin"
                    : path.Contains("Hero_Blacksmith") ? "Blacksmith"
                    : path.Contains("Hero_Knight") ? "Knight" : "";

                foreach (var a in assets)
                {
                    if (!(a is Material m)) continue;
                    string mn = m.name;
                    Material target = ResolveMaterial(mn, lib, isHouseB, heroTag);
                    if (target != null)
                    {
                        var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), mn);
                        imp.AddRemap(id, target);
                        changed = true;
                    }
                }

                if (changed)
                {
                    imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                    imp.SaveAndReimport();
                    count++;
                }
            }
            Debug.Log($"[VisualFixer] {folder} altında {count} FBX modeli canlı PBR materyallere bağlandı.");
        }

        private static Material ResolveMaterial(string rawName, Dictionary<string, Material> lib, bool isHouseB, string heroTag)
        {
            if (isHouseB && rawName.Contains("KK_Roof")) return lib["KK_RoofBlue"];
            if (!string.IsNullOrEmpty(heroTag))
            {
                if (rawName.Contains("VanguardBodyMat") && lib.TryGetValue($"HeroBody_{heroTag}", out var hb)) return hb;
                if (rawName.Contains("Hero_Cape") && lib.TryGetValue($"HeroCape_{heroTag}", out var hc)) return hc;
            }
            if (lib.TryGetValue(rawName, out var exact)) return exact;

            string lo = rawName.ToLowerInvariant();
            if (lo.Contains("bark") || lo.Contains("trunk")) return lib["Tree_Bark"];
            if (lo.Contains("leaf") || lo.Contains("foliage") || lo.Contains("canopy") || lo.Contains("grass") || lo.Contains("green")) return lib["Tree_Leaf"];
            if (lo.Contains("portal") || lo.Contains("void") || lo.Contains("purple")) return lib["Portal_Glow"];
            if (lo.Contains("gold") || lo.Contains("brass")) return lib["T_Gold"];
            if (lo.Contains("wood") || lo.Contains("timber") || lo.Contains("handle")) return lib["T_Wood"];
            if (lo.Contains("stone") || lo.Contains("rock") || lo.Contains("pillar")) return lib["RT_Stone"];
            if (lo.Contains("roof")) return lib["KK_Roof"];
            if (lo.Contains("metal") || lo.Contains("iron") || lo.Contains("steel") || lo.Contains("blade")) return lib["KK_WeaponSteel"];
            if (lo.Contains("glow") || lo.Contains("rune") || lo.Contains("crystal") || lo.Contains("cyan")) return lib["PE_Vein"];
            if (lo.Contains("fire") || lo.Contains("ember") || lo.Contains("flame")) return lib["Forge_Embers"];
            if (lo.Contains("knight_texture") || lo.Contains("mage_texture") || lo.Contains("rogue_texture") || lo.Contains("barbarian_texture")) return lib["KK_WeaponSteel"];
            return null;
        }

        private static void FixSceneVisuals(string scenePath, Dictionary<string, Material> lib)
        {
            var sc = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            bool isDungeon = scenePath.Contains("Dungeon");
            bool isLogin = scenePath.Contains("Login");

            // Balanced vivid lighting (never blown-out white!)
            if (!isDungeon && !isLogin)
            {
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.32f, 0.56f, 0.84f);
                RenderSettings.ambientEquatorColor = new Color(0.52f, 0.64f, 0.74f);
                RenderSettings.ambientGroundColor = new Color(0.28f, 0.34f, 0.22f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogDensity = 0.0022f;
                RenderSettings.fogColor = new Color(0.56f, 0.78f, 0.92f);

                foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                {
                    if (l.type == LightType.Directional)
                    {
                        l.intensity = 1.05f;
                        l.color = new Color(1.0f, 0.92f, 0.78f);
                    }
                }
            }

            // Force-verify every Renderer in the scene has non-null, valid URP material (zero magenta!)
            int fixedCount = 0;
            int brokenCount = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var mats = r.sharedMaterials;
                bool isHouseB = r.transform.root.name.Contains("House_NorthEast") || r.transform.root.name.Contains("House_SouthEast") || r.gameObject.name.Contains("House_B");
                string heroTag = r.transform.root.name.Contains("NineMaro") || r.gameObject.name.Contains("Mage") ? "Mage"
                    : r.transform.root.name.Contains("Seren") || r.gameObject.name.Contains("Assassin") ? "Assassin"
                    : r.transform.root.name.Contains("Tilo") || r.gameObject.name.Contains("Blacksmith") ? "Blacksmith"
                    : r.transform.root.name.Contains("Kaptan") || r.gameObject.name.Contains("Knight") ? "Knight"
                    : r.gameObject.name.Contains("Archer") ? "Archer" : "";

                bool dirty = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || m.shader == null || m.shader.name == "Hidden/InternalErrorShader")
                    {
                        mats[i] = lib["KK_WhiteStone"];
                        dirty = true;
                        fixedCount++;
                        continue;
                    }
                    var mapped = ResolveMaterial(m.name, lib, isHouseB, heroTag);
                    if (mapped != null && mapped != m)
                    {
                        mats[i] = mapped;
                        dirty = true;
                        fixedCount++;
                    }
                    else if (m.HasProperty("_BaseColor") && m.GetTexture("_BaseMap") == null && m.GetColor("_BaseColor") == Color.white && !m.name.StartsWith("Mat_"))
                    {
                        mats[i] = lib["KK_WhiteStone"];
                        dirty = true;
                        fixedCount++;
                    }
                }
                if (dirty) r.sharedMaterials = mats;
                foreach (var vm in r.sharedMaterials)
                {
                    if (vm == null || vm.shader == null || vm.shader.name == "Hidden/InternalErrorShader")
                        brokenCount++;
                }
            }

            EditorSceneManager.MarkSceneDirty(sc);
            EditorSceneManager.SaveScene(sc, scenePath);
            Debug.Log($"[VisualFixer] {Path.GetFileName(scenePath)}: {fixedCount} materyal slotu onarıldı | KalanBozukSlot={brokenCount}");
        }

        private static void TuneVolumeProfile(string path)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null) return;
            if (profile.TryGet<Tonemapping>(out var tm)) { tm.mode.overrideState = true; tm.mode.value = TonemappingMode.ACES; }
            if (profile.TryGet<Bloom>(out var bl))
            {
                bl.intensity.overrideState = true; bl.intensity.value = 0.24f;
                bl.threshold.overrideState = true; bl.threshold.value = 1.25f;
            }
            if (profile.TryGet<ColorAdjustments>(out var ca))
            {
                ca.postExposure.overrideState = true; ca.postExposure.value = -0.10f;
                ca.saturation.overrideState = true; ca.saturation.value = 22f;
                ca.contrast.overrideState = true; ca.contrast.value = 14f;
            }
            EditorUtility.SetDirty(profile);
        }

        private static void UpdateEnvMat(string path, string texFolder, Color tint, float smoothness, Vector2 tiling)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) return;
            mat.shader = Shader.Find("Universal Render Pipeline/Lit");
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Smoothness", smoothness);
            var diff = LoadTex($"{texFolder}/Diffuse");
            var nor = LoadTex($"{texFolder}/nor_gl");
            if (diff != null) { mat.SetTexture("_BaseMap", diff); mat.SetTextureScale("_BaseMap", tiling); }
            if (nor != null) { mat.SetTexture("_BumpMap", nor); mat.SetTextureScale("_BumpMap", tiling); mat.EnableKeyword("_NORMALMAP"); }
            EditorUtility.SetDirty(mat);
        }

        private static Material MakePbr(string name, string texFolder, Color tint, float smoothness, float metallic = 0f, Vector2? tiling = null)
        {
            string p = $"{MatRoot}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, p);
            }
            mat.shader = Shader.Find("Universal Render Pipeline/Lit");
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            var tile = tiling ?? Vector2.one;
            var diff = LoadTex($"{texFolder}/Diffuse");
            var nor = LoadTex($"{texFolder}/nor_gl");
            if (diff != null) { mat.SetTexture("_BaseMap", diff); mat.SetTextureScale("_BaseMap", tile); }
            if (nor != null) { mat.SetTexture("_BumpMap", nor); mat.SetTextureScale("_BumpMap", tile); mat.EnableKeyword("_NORMALMAP"); }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeSolid(string name, Color col, float smoothness, float metallic = 0f)
        {
            string p = $"{MatRoot}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, p);
            }
            mat.shader = Shader.Find("Universal Render Pipeline/Lit");
            mat.SetColor("_BaseColor", col);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeEmissive(string name, Color baseCol, Color emitCol)
        {
            var mat = MakeSolid(name, baseCol, 0.65f, 0.05f);
            mat.SetColor("_EmissionColor", emitCol);
            mat.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D LoadTex(string rel)
        {
            foreach (var ext in new[] { ".jpg", ".png" })
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexRoot}/{rel}{ext}");
                if (t != null) return t;
            }
            return null;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parts = path.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
