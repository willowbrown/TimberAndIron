using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AxeThrowing.EditorTools
{
    /// <summary>Creates the scene and settings, and builds the Windows player.</summary>
    public static class ProjectSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string MaterialPath = "Assets/Resources/Surface.mat";

        [MenuItem("Axe Throwing/Rebuild Scene")]
        public static void Setup()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory("Assets/Resources");

            // A material asset keeps the shader (and its emission variant) in the built game.
            if (AssetDatabase.LoadAssetAtPath<Material>(MaterialPath) == null)
            {
                var material = new Material(Shader.Find("Standard"));
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.black);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                AssetDatabase.CreateAsset(material, MaterialPath);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera";
            new GameObject("Game", typeof(Game));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.productName = "Timber and Iron";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.companyName = "WilBrown Creative";
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon.png");
            if (icon != null)
                PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            SetupAndroid(icon);
            AssetDatabase.SaveAssets();
        }

        static void SetupAndroid(Texture2D icon)
        {
            var android = UnityEditor.Build.NamedBuildTarget.Android;
            PlayerSettings.bundleVersion = "1.1.0";
            PlayerSettings.SetApplicationIdentifier(android, "net.wilbrown.timberandiron");
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            // Landscape either way up.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            var background = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icons/Background.png");
            var foreground = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icons/Foreground.png");
            foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(android))
            {
                PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(android, kind);
                foreach (PlatformIcon slot in icons)
                {
                    if (slot.maxLayerCount >= 2) slot.SetTextures(background, foreground);
                    else slot.SetTextures(icon);
                }
                PlayerSettings.SetPlatformIcons(android, kind, icons);
            }
        }

        [MenuItem("Axe Throwing/Build Android APK")]
        public static void BuildAndroid()
        {
            Directory.CreateDirectory("Build-release");
            EditorUserBuildSettings.buildAppBundle = false;
            var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes,
                "Build-release/TimberAndIron-android.apk", BuildTarget.Android, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("Build failed: " + report.summary.result);
            Debug.Log("Build succeeded: Build-release/TimberAndIron-android.apk");
        }

        [MenuItem("Axe Throwing/Build Windows Game")]
        public static void Build()
        {
            var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, "Build/AxeThrowing.exe",
                BuildTarget.StandaloneWindows64, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("Build failed: " + report.summary.result);
            Debug.Log("Build succeeded: Build/AxeThrowing.exe");
        }
    }
}
