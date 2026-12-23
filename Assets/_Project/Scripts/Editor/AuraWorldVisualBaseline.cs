using AuraWorld.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace AuraWorld.Editor
{
    /// <summary>
    /// AURA WORLD URP Visual Baseline kurulum aracı.
    /// docs/ART_BIBLE.md değerlerini aktif sahneye uygular:
    /// - ACES Tonemapping, Bloom (0.35 @ 1.05 HDR), Vignette (0.22), Color Adjustments (sat +8, contrast +6)
    /// - Ana kamera renderPostProcessing = true
    /// - DirectionalLight #FFF2DC, intensity 1.2, yumuşak gölge
    /// - Gradient Ambient (Gökyüzü #6AA4E8 / Ekvator #B9C8DC / Zemin #3A352E)
    /// </summary>
    public static class AuraWorldVisualBaseline
    {
        private const string ProfilePath = "Assets/_Project/Data/AuraWorldGlobalVolumeProfile.asset";

        [MenuItem("AURA WORLD/Görsel Temeli Uygula (Visual Baseline)")]
        public static void ApplyToActiveScene()
        {
            var urpAsset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urpAsset == null)
            {
                Debug.LogError("[VisualBaseline] URP aktif render pipeline değil.");
                return;
            }

            if (!urpAsset.supportsHDR)
            {
                urpAsset.supportsHDR = true;
                EditorUtility.SetDirty(urpAsset);
            }

            // 1. Quality tier (Desktop için en yüksek)
            int maxTier = QualitySettings.names.Length - 1;
            if (maxTier >= 0)
            {
                QualitySettings.SetQualityLevel(maxTier, applyExpensiveChanges: true);
            }

            // 2. Volume Profile oluştur / güncelle
            EnsureDirectory("Assets/_Project/Data");
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }

            if (!profile.TryGet<Tonemapping>(out var tonemapping))
                tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.ACES;

            if (!profile.TryGet<Bloom>(out var bloom))
                bloom = profile.Add<Bloom>(true);
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.35f;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.05f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.65f;

            if (!profile.TryGet<Vignette>(out var vignette))
                vignette = profile.Add<Vignette>(true);
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.22f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.40f;

            if (!profile.TryGet<ColorAdjustments>(out var colorAdj))
                colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = 8f;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 6f;

            EditorUtility.SetDirty(profile);

            // 3. Global Volume GameObject
            var existingVol = Object.FindFirstObjectByType<Volume>();
            if (existingVol == null)
            {
                var volGo = new GameObject("Global Volume");
                existingVol = volGo.AddComponent<Volume>();
            }
            existingVol.isGlobal = true;
            existingVol.sharedProfile = profile;
            existingVol.gameObject.layer = 0;

            // 4. Ana kamera Post-Processing
            var cam = Camera.main;
            if (cam != null)
            {
                var camData = cam.GetUniversalAdditionalCameraData();
                camData.renderPostProcessing = true;
                camData.volumeLayerMask |= (1 << existingVol.gameObject.layer);
                EditorUtility.SetDirty(camData);
            }

            // 5. Ana yönlü güneş ışığı
            Light keyLight = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional)
                {
                    keyLight = l;
                    break;
                }
            }
            if (keyLight != null)
            {
                keyLight.color = AuraPalette.SunWarmIvory;
                keyLight.intensity = 1.2f;
                keyLight.shadows = LightShadows.Soft;
                keyLight.transform.rotation = Quaternion.Euler(42f, -38f, 0f);
                EditorUtility.SetDirty(keyLight);
            }

            // 6. Gradient Ambient (soğuk gökyüzü, nötr ekvator, sıcak zemin)
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.416f, 0.643f, 0.910f);     // #6AA4E8
            RenderSettings.ambientEquatorColor = new Color(0.725f, 0.784f, 0.863f); // #B9C8DC
            RenderSettings.ambientGroundColor = AuraPalette.AmbientGroundWarm;      // #3A352E

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[VisualBaseline] AURA WORLD URP Visual Baseline başarıyla uygulandı.");
        }

        private static void EnsureDirectory(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath)) return;
            var parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
