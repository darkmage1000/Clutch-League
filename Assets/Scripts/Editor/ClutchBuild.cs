using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ClutchLeague.EditorTools
{
    public static class ClutchBuild
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string ApkPath = "Builds/ClutchLeague.apk";

        [MenuItem("Clutch/Setup Scene")]
        public static void SetupScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var cam = new GameObject("Main Camera") { tag = "MainCamera" };
                var c = cam.AddComponent<Camera>();
                c.orthographic = true; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.055f, 0.06f, 0.085f);
                cam.transform.position = new Vector3(0, 0, -10);
                cam.AddComponent<AudioListener>();
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EnsureFxMaterial();
            ApplyPlayerSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("Clutch League: scene + player settings ready. Open " + ScenePath + " and press Play.");
        }

        /// <summary>The additive glow material for effects (kept in Resources so its shader ships in builds).</summary>
        public static void EnsureFxMaterial()
        {
            const string path = "Assets/Resources/FxAdditive.mat";
            var sh = Shader.Find("Clutch/SpriteAdditive");
            if (sh == null) { Debug.LogWarning("Clutch League: Clutch/SpriteAdditive shader missing; effects will use normal blending."); return; }
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) { if (existing.shader != sh) { existing.shader = sh; EditorUtility.SetDirty(existing); AssetDatabase.SaveAssets(); } return; }
            Directory.CreateDirectory("Assets/Resources");
            AssetDatabase.CreateAsset(new Material(sh), path);
            AssetDatabase.SaveAssets();
        }

        public static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "Clutch League Studio";
            PlayerSettings.productName = "Clutch League";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.clutchleague.game");
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.runInBackground = false;
        }

        [MenuItem("Clutch/Build Android APK")]
        public static void BuildApk()
        {
            SetupScene();
            AppIcon.Apply();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            Directory.CreateDirectory("Builds");
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"Clutch League APK: {report.summary.result}, {report.summary.totalSize / (1024 * 1024)} MB -> {ApkPath}");
        }
    }
}
