using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ScrapFighter.EditorTools
{
    /// <summary>
    /// Project setup and batch builds (RSB-T2). Unity 7 has no built-in pipeline, so this makes the URP asset (no HDR,
    /// no post: the look is four flat reds), the one material the game clones at runtime (kept in Resources so its
    /// shader ships), the empty scene the game boots into, and the player settings.
    /// </summary>
    public static class BuildScript
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string PipelinePath = "Assets/Settings/ScrapFighterURP.asset";
        const string RendererPath = "Assets/Settings/ScrapFighterURP_Renderer.asset";
        const string MaterialPath = "Assets/Resources/Materials/servo-shade-00.mat";
        const string MetalMaterialPath = "Assets/Resources/Materials/servo-metal-00.mat";

        [MenuItem("ScrapFighter/Setup Project")]
        public static void Setup()
        {
            EnsurePipeline();
            EnsureMaterial();
            EnsureScene();
            ApplyPlayerSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[ScrapFighter] project set up");
        }

        public static void SetupAndExit()
        {
            Setup();
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        [MenuItem("ScrapFighter/Build Windows")]
        public static void BuildWindows()
        {
            // -buildOut DIR builds somewhere else, for when a running copy holds the usual one.
            string[] args = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(args, "-buildOut");
            string dir = at >= 0 && at + 1 < args.Length ? args[at + 1] : "Build/Windows";
            Build(BuildTarget.StandaloneWindows64, dir + "/ScrapFighter.exe");
        }

        static void Build(BuildTarget target, string outPath)
        {
            Setup();
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outPath,
                target = target,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("[ScrapFighter] build " + report.summary.result + " -> " + outPath + " (" + report.summary.totalSize + " bytes)");
            if (report.summary.result == BuildResult.Succeeded) WriteServer(Path.GetDirectoryName(outPath));
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        [System.Serializable]
        sealed class Hosting { public string server; }

        /// <summary>
        /// Tells the build where its room server is (RSB-T60), from the hosting settings git ignores. The repo is public, so
        /// the address is never written to the log. Without the settings the game says online play isn't set up.
        /// </summary>
        static void WriteServer(string dir)
        {
            const string settings = "tools/hosting/hosting.local.json";
            string file = Path.Combine(dir, "server.txt");
            string server = File.Exists(settings) ? JsonUtility.FromJson<Hosting>(File.ReadAllText(settings))?.server : null;
            if (string.IsNullOrEmpty(server))
            {
                if (File.Exists(file)) File.Delete(file);
                Debug.Log("[ScrapFighter] no room server set up: online play is off in this build");
                return;
            }
            File.WriteAllText(file, server + "\n");
            Debug.Log("[ScrapFighter] room server written to server.txt");
        }

        static void EnsurePipeline()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (asset == null)
            {
                Directory.CreateDirectory("Assets/Settings");
                var data = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(data, RendererPath);
                asset = UniversalRenderPipelineAsset.Create(data);
                AssetDatabase.CreateAsset(asset, PipelinePath);
            }
            asset.supportsHDR = true;     // a hit flash tints past 1 before the shader clamps it
            asset.msaaSampleCount = 4;    // the wireframe edges are thin lines; MSAA keeps them from crawling
            EditorUtility.SetDirty(asset);
            GraphicsSettings.defaultRenderPipeline = asset;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        static void EnsureMaterial()
        {
            EnsureMaterial(MaterialPath, "ScrapFighter/Shade");
            EnsureMaterial(MetalMaterialPath, "ScrapFighter/Metal");   // RSB-T22: the robots' armour
        }

        static void EnsureMaterial(string path, string shaderName)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            Shader shader = Shader.Find(shaderName);
            if (shader == null) { Debug.LogError("[ScrapFighter] shader " + shaderName + " missing"); return; }
            AssetDatabase.CreateAsset(new Material(shader), path);
        }

        static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Directory.CreateDirectory("Assets/Scenes");
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "MindAttic";
            PlayerSettings.productName = "Scrap Fighter";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.mindattic.scrapfighter");
            PlayerSettings.bundleVersion = "0.1.0";
        }
    }
}
