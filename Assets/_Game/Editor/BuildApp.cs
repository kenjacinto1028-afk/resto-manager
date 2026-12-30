using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Cafe.EditorTools
{
    /// <summary>
    /// Makes the double-click Windows app. Run it with "Rebuild Isometric Cafe.bat" or the Unity menu Cafe > Build Windows app.
    /// Everything the app needs is set here, so a fresh clone builds the same app.
    /// </summary>
    public static class BuildApp
    {
        private const string Generated = "Assets/_Game/BuildGenerated";   // made by each build, not in git
        private const string ScenePath = Generated + "/App.unity";

        [MenuItem("Cafe/Build Windows app")]
        public static void Build()
        {
            string output = Environment.GetEnvironmentVariable("CAFE_BUILD_DIR");
            if (string.IsNullOrEmpty(output)) output = "Builds/New";

            string name = Environment.GetEnvironmentVariable("CAFE_PRODUCT_NAME");   // test builds use their own saves
            if (string.IsNullOrEmpty(name)) name = "Isometric Cafe";

            Directory.CreateDirectory(Generated + "/Resources/KeepShaders");
            KeepShaderVariants();
            MakeScene();
            Settings(name);

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Path.Combine(output, "Isometric Cafe.exe"),
                target = BuildTarget.StandaloneWindows64,
            });

            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Build failed with " + report.summary.totalErrors + " errors.");
            Debug.Log("CAFE BUILD OK: " + report.summary.outputPath);
        }

        // The game makes its materials in code, so Unity cannot see which looks it needs and would leave
        // them out of the app. These small materials tell it to keep glowing windows and see-through rain.
        private static void KeepShaderVariants()
        {
            Shader standard = Shader.Find("Standard");
            Keep("Plain", standard);
            Keep("Glow", standard, "_EMISSION");
            Keep("SeeThrough", standard, "_ALPHABLEND_ON");
            Keep("Unlit", Shader.Find("Unlit/Color"));
            Keep("Sprite", Shader.Find("Sprites/Default"));
        }

        private static void Keep(string name, Shader shader, string keyword = null)
        {
            string path = Generated + "/Resources/KeepShaders/" + name + ".mat";
            AssetDatabase.DeleteAsset(path);
            Material m = new Material(shader);
            if (keyword != null) m.EnableKeyword(keyword);
            if (keyword == "_EMISSION") m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            AssetDatabase.CreateAsset(m, path);
        }

        // The scene is empty on purpose (Bootstrap builds the world). Fog is switched on here because
        // Unity only keeps the fog shading that the built scenes use.
        private static void MakeScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 1000f;
            RenderSettings.fogEndDistance = 2000f;
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static void Settings(string name)
        {
            PlayerSettings.companyName = "DefaultCompany";   // saves: AppData\LocalLow\DefaultCompany\<productName>
            PlayerSettings.productName = name;
            PlayerSettings.colorSpace = ColorSpace.Gamma;    // what the game has been tuned and tested with
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.SplashScreen.show = false;
            // Unity crashed once inside its DirectX 12 graphics jobs (GfxTaskExecutorD3D12 waiting for a job, no game code). Without the jobs
            // that wait is gone. DirectX 11 would avoid it too, but was about half as fast on busy streets (67 against 128 fps).
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, true);
            PlayerSettings.graphicsJobs = false;
            QualitySettings.SetQualityLevel(QualitySettings.names.Length - 1, true);

            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Editor/AppIcon.png");
            if (icon != null)
            {
                int count = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application).Length;
                PlayerSettings.SetIcons(NamedBuildTarget.Standalone, Enumerable.Repeat(icon, count).ToArray(), IconKind.Application);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
