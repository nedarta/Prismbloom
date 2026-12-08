using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Prismbloom.EditorTools
{
    /// <summary>
    /// One-shot project configuration: player settings, URP 2D pipeline, main scene
    /// and build settings. Safe to run repeatedly; used by BuildScript before building.
    /// </summary>
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/Scenes/Main.unity";
        private const string SettingsDir = "Assets/Settings";
        private const string RendererPath = SettingsDir + "/Renderer2D.asset";
        private const string PipelinePath = SettingsDir + "/UniversalRenderPipeline.asset";

        [MenuItem("Prismbloom/Setup Project")]
        public static void Setup()
        {
            ConfigurePlayerSettings();
            EnsureUrp();
            EnsureRuntimeMaterialTemplates();
            EnsureScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Prismbloom] Project setup complete.");
        }

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "Prismbloom";
            PlayerSettings.productName = "Prismbloom";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.prismbloom.game");
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);

            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            QualitySettings.vSyncCount = 0;

            EnsureNewInputSystem();
        }

        /// <summary>
        /// The game uses the new Input System. With "Input Manager (Old)" active the UI
        /// module and touch input silently receive nothing, so force the setting.
        /// </summary>
        private static void EnsureNewInputSystem()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null || prop.intValue == 1 || prop.intValue == 2) return;
            prop.intValue = 1;
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[Prismbloom] Enabled the new Input System (restart the editor if it was open).");
        }

        private static void EnsureUrp()
        {
            if (!AssetDatabase.IsValidFolder(SettingsDir))
                AssetDatabase.CreateFolder("Assets", "Settings");

            // The 3D board renders through URP's 2D renderer with a custom SoftLit
            // shader. URP's Forward renderer would drag in the Lit mega-shader
            // (589,824 Android variants, hours of shader compilation) for no visual
            // gain at this scale. Renderer2D handles sprites, our meshes (Universal2D
            // pass) and the additive beams in one pipeline.
            var renderer = AssetDatabase.LoadAssetAtPath<Renderer2DData>(RendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<Renderer2DData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);
            }

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            pipeline.supportsHDR = false;
            pipeline.msaaSampleCount = 1;
            pipeline.renderScale = 1f;
            pipeline.supportsCameraDepthTexture = false;
            pipeline.supportsCameraOpaqueTexture = false;
            EditorUtility.SetDirty(pipeline);

            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
            QualitySettings.shadows = UnityEngine.ShadowQuality.Disable;
            QualitySettings.antiAliasing = 0;
        }

        /// <summary>
        /// Materials are created at runtime, so the shaders must survive the build.
        /// Instead of always-including URP's mega shaders (which explodes into
        /// hundreds of thousands of shader variants), keep one simple material of
        /// each kind in Resources. Only the variants those materials use are built.
        /// </summary>
        private static void EnsureRuntimeMaterialTemplates()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Materials"))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
                AssetDatabase.CreateFolder("Assets/Resources", "Materials");
            }
            EnsureMaterial("Assets/Resources/Materials/SpriteUnlitTemplate.mat", "Universal Render Pipeline/2D/Sprite-Unlit-Default");
        }

        private static void EnsureMaterial(string path, string shaderName)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogWarning("[Prismbloom] Shader not found for material template: " + shaderName);
                return;
            }
            AssetDatabase.CreateAsset(new Material(shader) { name = Path.GetFileNameWithoutExtension(path) }, path);
        }

        private static void EnsureScene()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var root = new GameObject("Prismbloom");
                root.AddComponent<GameApp>();
                EditorSceneManager.SaveScene(scene, ScenePath);
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
