using AuraWorld.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AuraWorld.Editor
{
    public static class AuraWorldUISetup
    {
        [MenuItem("AURA WORLD/MMORPG UI (HUD + Modallar) Ekle")]
        public static void AttachUIToScenes()
        {
            Attach("Assets/_Project/Scenes/02_AuraWorldHub.unity");
            Attach("Assets/_Project/Scenes/03_DungeonGolem.unity");
            AssetDatabase.SaveAssets();
            Debug.Log("[UISetup] AuraMmoUI her iki sahneye başarıyla eklendi.");
        }

        private static void Attach(string scenePath)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var existing = GameObject.Find("AuraMmoUI");
            if (existing == null)
            {
                existing = new GameObject("AuraMmoUI");
            }
            if (existing.GetComponent<AuraMmoUI>() == null)
            {
                existing.AddComponent<AuraMmoUI>();
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, scenePath);
        }
    }
}
