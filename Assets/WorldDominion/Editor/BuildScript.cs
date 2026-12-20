using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace WorldDominion.Editor
{
    /// <summary>
    /// Android APK yığımı. Həm Unity menyusundan, həm də CI-dan (-executeMethod) çağırılır:
    /// Unity -batchmode -quit -projectPath . -executeMethod WorldDominion.Editor.BuildScript.BuildAndroid -customBuildPath build/WorldDominion.apk
    /// </summary>
    public static class BuildScript
    {
        const string ScenePath = "Assets/WorldDominion/Scenes/Main.unity";
        const string IconPath = "Assets/WorldDominion/Generated/AppIcon.png";
        const string BundleId = "com.knownns.worlddominion";

        [MenuItem("World Dominion/Android APK yığ")]
        public static void BuildAndroid()
        {
            string output = Arg("-customBuildPath");
            if (string.IsNullOrEmpty(output)) output = "Build/Android/WorldDominion.apk";
            if (!output.EndsWith(".apk", StringComparison.OrdinalIgnoreCase)) output = Path.Combine(output, "WorldDominion.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));

            Configure();
            string scene = EnsureScene();

            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = false;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { scene },
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log("[WorldDominion] Build nəticəsi: " + s.result + ", ölçü: " + s.totalSize + " bayt, müddət: " + s.totalTime + ", fayl: " + output);
            if (s.result != BuildResult.Succeeded)
                throw new Exception("Android build uğursuz oldu: " + s.result + " (xəta sayı: " + s.totalErrors + ")");
        }

        static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }

        static void Configure()
        {
            PlayerSettings.companyName = "knownns";
            PlayerSettings.productName = "World Dominion";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, BundleId);

            string version = Arg("-wdVersion") ?? Environment.GetEnvironmentVariable("WD_VERSION");
            if (string.IsNullOrEmpty(version)) version = "1.0.0";
            PlayerSettings.bundleVersion = version;
            int code;
            if (!int.TryParse(Arg("-wdVersionCode") ?? Environment.GetEnvironmentVariable("WD_VERSION_CODE"), out code) || code <= 0) code = 1;
            PlayerSettings.Android.bundleVersionCode = code;

            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Low);
            PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.Android.forceSDCardPermission = false;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.runInBackground = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color(0.043f, 0.059f, 0.078f);

            var icon = EnsureIcon();
            if (icon != null)
            try
            {
                var sizes = PlayerSettings.GetIconSizesForTargetGroup(BuildTargetGroup.Android);
                var icons = new Texture2D[sizes.Length];
                for (int i = 0; i < icons.Length; i++) icons[i] = icon;
                PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, icons);
                PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { icon });
            }
            catch (Exception e) { Debug.LogWarning("[WorldDominion] İkon təyin edilmədi: " + e.Message); }
            AssetDatabase.SaveAssets();
        }

        static string EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                // Səhnə boşdur: bütün interfeys AppController tərəfindən koddan yaradılır.
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            return ScenePath;
        }

        /// <summary>Tətbiq ikonunu prosedural yaradır: qızılı ulduz və qalxan, tünd fon.</summary>
        static Texture2D EnsureIcon()
        {
            if (!File.Exists(IconPath))
            {
                const int n = 512;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                var bg = new Color(0.043f, 0.059f, 0.078f);
                var gold = new Color(0.79f, 0.64f, 0.15f);
                var dark = new Color(0.43f, 0.35f, 0.09f);
                for (int y = 0; y < n; y++)
                {
                    for (int x = 0; x < n; x++)
                    {
                        float u = (x - n / 2f) / (n / 2f), v = (y - n / 2f) / (n / 2f);
                        Color c = bg;
                        // Qalxan konturu
                        float shieldTop = 0.62f, shieldW = 0.62f - Mathf.Max(0, -v) * 0.45f;
                        bool inShield = v < shieldTop && v > -0.78f && Mathf.Abs(u) < shieldW && (v > -0.2f || Mathf.Abs(u) < (v + 0.78f) * 1.1f);
                        bool inInner = v < shieldTop - 0.06f && v > -0.7f && Mathf.Abs(u) < shieldW - 0.06f && (v > -0.2f || Mathf.Abs(u) < (v + 0.7f) * 1.0f);
                        if (inShield) c = gold;
                        if (inInner) c = new Color(0.08f, 0.10f, 0.14f);
                        // Beşguşəli ulduz
                        float ang = Mathf.Atan2(v - 0.02f, u), r = Mathf.Sqrt(u * u + (v - 0.02f) * (v - 0.02f));
                        float k = Mathf.Cos(Mathf.PI / 5f) / Mathf.Cos(Mathf.Repeat(ang + Mathf.PI / 2f, 2 * Mathf.PI / 5f) - Mathf.PI / 5f);
                        if (inInner && r < 0.36f * Mathf.Lerp(0.45f, 1f, Mathf.Clamp01((k - 0.809f) / 0.191f + 0.0f))) c = gold;
                        if (inInner && r < 0.12f) c = dark;
                        tex.SetPixel(x, y, c);
                    }
                }
                tex.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(IconPath));
                File.WriteAllBytes(IconPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(IconPath);
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        }
    }
}
