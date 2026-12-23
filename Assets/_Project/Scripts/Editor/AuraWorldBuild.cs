using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace AuraWorld.Editor
{
    public static class AuraWorldBuild
    {
        [MenuItem("KABUK YEMİNİ/Windows Build Al (KABUK_YEMINI.exe)")]
        public static void BuildKabukYeminiWin64()
        {
            string buildDir = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "KabukYemini");
            Directory.CreateDirectory(buildDir);
            string exePath = Path.Combine(buildDir, "KABUK_YEMINI.exe");

            PlayerSettings.productName = "KABUK YEMINI";
            PlayerSettings.companyName = "AURAEGG";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            string[] scenes =
            {
                "Assets/_Project/Scenes/01_Login.unity",
                "Assets/_Project/Scenes/02_CharacterCreate.unity",
                "Assets/_Project/Scenes/03_Kiyikoy.unity",
                "Assets/_Project/Scenes/03_DungeonGolem.unity"
            };

            var opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[BuildKabuk] BAŞARILI! Path={exePath} SizeMB={summary.totalSize / (1024f * 1024f):F1} Duration={summary.totalTime.TotalSeconds:F1}s");
            }
            else
            {
                Debug.LogError($"[BuildKabuk] BAŞARISIZ: {summary.result} Errors={summary.totalErrors}");
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("AURA WORLD/Windows Build Al (1280x720)")]
        public static void BuildWindows64()
        {
            string buildDir = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "Win64");
            Directory.CreateDirectory(buildDir);
            string exePath = Path.Combine(buildDir, "AURA_WORLD.exe");

            PlayerSettings.productName = "AURA WORLD";
            PlayerSettings.companyName = "AURAEGG";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            string[] scenes =
            {
                "Assets/_Project/Scenes/02_AuraWorldHub.unity",
                "Assets/_Project/Scenes/03_DungeonGolem.unity"
            };

            var opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[BuildWin64] BAŞARILI! Path={exePath} SizeMB={summary.totalSize / (1024f * 1024f):F1} Duration={summary.totalTime.TotalSeconds:F1}s");
            }
            else
            {
                Debug.LogError($"[BuildWin64] BAŞARISIZ: {summary.result} Errors={summary.totalErrors}");
                EditorApplication.Exit(1);
            }
        }

        public static void BuildSampleTest()
        {
            BuildSingleScene("Assets/Scenes/SampleScene.unity", "Builds/TestSample/TestSample.exe", "TestSample");
        }

        public static void BuildDungeonOnlyTest()
        {
            BuildSingleScene("Assets/_Project/Scenes/03_DungeonGolem.unity", "Builds/TestDungeon/TestDungeon.exe", "TestDungeon");
        }

        public static void BuildExactTest()
        {
            // A) Without Companion_Parrot (the only SkinnedMeshRenderer)
            var sA = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/02_AuraWorldHub.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
            var parrot = GameObject.Find("Companion_Parrot");
            if (parrot != null) Object.DestroyImmediate(parrot);
            string pA = "Assets/_Project/Scenes/_tmp_A.unity";
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sA, pA);
            BuildSingleScene(pA, "Builds/Exact/A_NoParrot/Test.exe", "Exact_A");
            AssetDatabase.DeleteAsset(pA);

            // B) Without Story_NPCs (sanity check)
            var sB = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/02_AuraWorldHub.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
            var npcs = GameObject.Find("Story_NPCs");
            if (npcs != null) Object.DestroyImmediate(npcs);
            string pB = "Assets/_Project/Scenes/_tmp_B.unity";
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sB, pB);
            BuildSingleScene(pB, "Builds/Exact/B_NoNpcs/Test.exe", "Exact_B");
            AssetDatabase.DeleteAsset(pB);

            // C) Story_NPCs replaced by 6 cubes (test NpcInteractable + count)
            var sC = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/02_AuraWorldHub.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
            var npcsC = GameObject.Find("Story_NPCs");
            if (npcsC != null)
            {
                Object.DestroyImmediate(npcsC);
                var r = new GameObject("Story_NPCs");
                for (int i = 0; i < 6; i++)
                {
                    var cube = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    cube.transform.SetParent(r.transform, false);
                    cube.transform.localPosition = new Vector3(-6 + i * 2.4f, 1f, -6f);
                    cube.AddComponent<AuraWorld.World.NpcInteractable>();
                }
            }
            string pC = "Assets/_Project/Scenes/_tmp_C.unity";
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sC, pC);
            BuildSingleScene(pC, "Builds/Exact/C_Capsules/Test.exe", "Exact_C");
            AssetDatabase.DeleteAsset(pC);
        }

        private static void BuildSingleScene(string scenePath, string relExe, string label)
        {
            string exePath = Path.Combine(Directory.GetCurrentDirectory(), relExe);
            Directory.CreateDirectory(Path.GetDirectoryName(exePath));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { scenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            Debug.Log($"[{label}] Result={report.summary.result} SizeMB={report.summary.totalSize / (1024f * 1024f):F1}");
        }
    }
}
