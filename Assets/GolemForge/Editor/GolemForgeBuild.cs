using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
#if UNITY_ANDROID
using UnityEditor.Android;
#endif

namespace GolemForge.EditorTools
{
    /// <summary>
    /// Project setup + the Android build entry point used by GitHub Actions (GameCI).
    /// Menu: Golem Forge > Configure Project (creates the scene, sets Android player settings and the icon).
    /// </summary>
    public static class GolemForgeBuild
    {
        const string ScenePath = "Assets/GolemForge/Scenes/Main.unity";
        const string IconPath = "Assets/GolemForge/Icon/icon.png";
        const string IconBgPath = "Assets/GolemForge/Icon/icon_bg.png";
        const string IconFgPath = "Assets/GolemForge/Icon/icon_fg.png";

        [MenuItem("Golem Forge/Configure Project")]
        public static void Configure()
        {
            EnsureScene();

            PlayerSettings.productName = "Golem Forge";
            PlayerSettings.companyName = "polemarxos";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.polemarxos.golemforge");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.forceInternetPermission = false;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color(0.11f, 0.13f, 0.19f);
            PlayerSettings.runInBackground = false;

            ApplyIcons();
            AssetDatabase.SaveAssets();
            Debug.Log("[GolemForge] Project configured.");
        }

        static Texture2D LoadTex(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null && (imp.textureCompression != TextureImporterCompression.Uncompressed || imp.mipmapEnabled || !imp.alphaIsTransparency))
            {
                imp.textureType = TextureImporterType.Default;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void ApplyIcons()
        {
            var icon = LoadTex(IconPath);
            if (icon == null) { Debug.LogWarning("[GolemForge] icon missing: " + IconPath); return; }
            var bg = LoadTex(IconBgPath);
            var fg = LoadTex(IconFgPath);

            // Default icon (used by every platform unless overridden)
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

#if UNITY_ANDROID
            // Android: legacy, round and adaptive (background + foreground layers) icons
            SetKind(AndroidPlatformIconKind.Legacy, icon, null);
            SetKind(AndroidPlatformIconKind.Round, icon, null);
            if (bg != null && fg != null) SetKind(AndroidPlatformIconKind.Adaptive, bg, fg);
#endif
        }

        static void SetKind(PlatformIconKind kind, Texture2D layer0, Texture2D layer1)
        {
            var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (var pi in icons)
            {
                if (layer1 != null && pi.maxLayerCount >= 2) pi.SetTextures(layer0, layer1);
                else pi.SetTexture(layer0);
            }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        }

        static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
                var sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        /// <summary>Entry point for CI: -executeMethod GolemForge.EditorTools.GolemForgeBuild.BuildAndroid</summary>
        public static void BuildAndroid()
        {
            Configure();

            string path = Arg("-customBuildPath") ?? "Builds/Android/GolemForge.apk";
            if (!path.EndsWith(".apk") && !path.EndsWith(".aab")) path = Path.Combine(path, "GolemForge.apk");
            if (int.TryParse(Arg("-androidVersionCode"), out int code) && code > 0) PlayerSettings.Android.bundleVersionCode = code;
            // Signing: CI must use the permanent key (a throwaway debug key would block updates on phones)
            string ks = Arg("-androidKeystoreName"), ksPass = Arg("-androidKeystorePass");
            string alias = Arg("-androidKeyaliasName"), aliasPass = Arg("-androidKeyaliasPass");
            if (!string.IsNullOrEmpty(ks) && File.Exists(ks) && !string.IsNullOrEmpty(ksPass))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = Path.GetFullPath(ks);
                PlayerSettings.Android.keystorePass = ksPass;
                PlayerSettings.Android.keyaliasName = alias;
                PlayerSettings.Android.keyaliasPass = aliasPass;
                Debug.Log("[GolemForge] Signing with the release key");
            }
            else
            {
                // No release key yet: build with Unity's debug key so the game can still be tested.
                // Add ANDROID_KEYSTORE_BASE64 / ANDROID_KEYSTORE_PASS secrets for a permanent key (needed for updates to install over each other).
                PlayerSettings.Android.useCustomKeystore = false;
                Debug.LogWarning("[GolemForge] DEBUG-SIGNED BUILD: no release keystore secrets found");
            }
            string ver = Arg("-versionName");
            if (!string.IsNullOrEmpty(ver)) PlayerSettings.bundleVersion = ver;
            EditorUserBuildSettings.buildAppBundle = path.EndsWith(".aab");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            });
            Debug.Log("[GolemForge] Build " + report.summary.result + " -> " + path + " (" + report.summary.totalSize / (1024 * 1024) + " MB)");
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return null;
        }
    }
}
