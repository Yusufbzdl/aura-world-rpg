using System.IO;
using UnityEditor;
using UnityEngine;

namespace AuraWorld.Editor
{
    /// <summary>
    /// Aşama 2 Asset Import Normalizer:
    /// - Poly Haven normal map'leri (nor_gl) NormalMap tipine ayarlar.
    /// - Tüm _Project/Art modellerini içe aktarır, materyal ve sayıları raporlar.
    /// </summary>
    public static class AuraWorldAssetImporter
    {
        [MenuItem("AURA WORLD/Aşama 2 Asset Doğrula ve Normalize Et")]
        public static void NormalizeAndAudit()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            // 1. Normal map işaretleme
            int fixedNormals = 0;
            string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Art/Textures" });
            foreach (string guid in texGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string fileName = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                if (fileName.Contains("nor_gl") || fileName.Contains("normal"))
                {
                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (importer != null && importer.textureType != TextureImporterType.NormalMap)
                    {
                        importer.textureType = TextureImporterType.NormalMap;
                        importer.SaveAndReimport();
                        fixedNormals++;
                    }
                }
            }

            // 2. FBX model sayımı ve malzeme/URP kontrolü
            string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Project/Art" });
            int brokenMats = 0;
            int totalMeshes = 0;
            foreach (string guid in modelGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) continue;
                var renderers = go.GetComponentsInChildren<Renderer>(true);
                totalMeshes += renderers.Length;
                foreach (var r in renderers)
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || m.shader == null || m.shader.name.Contains("Error") || m.shader.name == "Standard")
                        {
                            brokenMats++;
                        }
                    }
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[AssetAudit] Models={modelGuids.Length}, Renderers={totalMeshes}, Textures={texGuids.Length}, FixedNormalMaps={fixedNormals}, NonURPOrBrokenMaterials={brokenMats}");
        }
    }
}
