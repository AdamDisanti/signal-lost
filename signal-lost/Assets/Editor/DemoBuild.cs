using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace SignalLost.Editor
{
    /// <summary>
    /// Builds the playable demo (meeting notes 10-23): the title screen first, then the tutorial demo, and nothing
    /// else. Output goes to <c>signal-lost/Builds/</c> (git-ignored) and is zipped, ready to hand to testers:
    /// <list type="bullet">
    /// <item><b>Signal Lost > Build > Mac Demo</b>: <c>Builds/Mac/Signal Lost Demo.app</c> and <c>Builds/SignalLostDemo-Mac.zip</c>.</item>
    /// <item><b>Signal Lost > Build > Windows Demo (.exe)</b>: <c>Builds/Windows/Signal Lost Demo.exe</c> and
    /// <c>Builds/SignalLostDemo-Windows.zip</c>. Needs Unity Hub's "Windows Build Support (Mono)" module for 6000.6.2f1.</item>
    /// </list>
    /// Batch: <c>-executeMethod SignalLost.Editor.DemoBuild.MacBatch</c> or <c>.WindowsBatch</c>.
    /// </summary>
    internal static class DemoBuild
    {
        public const string ProductName = "Signal Lost";
        public const string Version = "0.1.0-demo";
        private const string Output = "Builds";

        /// <summary>The demo's scenes, in order: the game starts on the first.</summary>
        public static string[] Scenes => new[] { CoreSceneSetup.MainMenuPath, TutorialLevelBuilder.ScenePath };

        [MenuItem("Signal Lost/Build/Mac Demo")]
        public static void Mac() => Build(BuildTarget.StandaloneOSX, "Mac/Signal Lost Demo.app", "SignalLostDemo-Mac.zip", Scenes, Version);

        [MenuItem("Signal Lost/Build/Windows Demo (.exe)")]
        public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Windows/Signal Lost Demo.exe", "SignalLostDemo-Windows.zip", Scenes, Version);

        public static void MacBatch() => Batch(Mac);
        public static void WindowsBatch() => Batch(Windows);

        // ---------- The full game, for team playtests (12-06) ----------

        public const string PlaytestVersion = "0.2.0-playtest";

        /// <summary>
        /// Every island in story order (Adam's final order, 12-05): the title screen, the Prologue (New Game plays it
        /// first; a build without it silently skipped to the tutorial until 12-07), the tutorial meadow, the Crystal
        /// Caves, the Mudlands, the Desert Dunes and the Wasteland (the finale and the ending). Sailing works between
        /// them; the testing tools (Settings > Developer) stay in, so testers can jump ahead.
        /// </summary>
        public static string[] FullGameScenes => new[]
        {
            CoreSceneSetup.MainMenuPath, "Assets/Scenes/Prologue.unity", TutorialLevelBuilder.ScenePath,
            "Assets/Scenes/Large Areas/CrystalCaves.unity", "Assets/Scenes/Large Areas/Mudlands.unity",
            "Assets/Scenes/Large Areas/DesertDunes.unity", "Assets/Scenes/Large Areas/Wasteland.unity",
        };

        [MenuItem("Signal Lost/Build/Mac Full Game (playtest)")]
        public static void MacFullGame() => Build(BuildTarget.StandaloneOSX, "MacFull/Signal Lost Playtest.app", "SignalLostPlaytest-Mac.zip", FullGameScenes, PlaytestVersion);

        [MenuItem("Signal Lost/Build/Windows Full Game (playtest, .exe)")]
        public static void WindowsFullGame() => Build(BuildTarget.StandaloneWindows64, "WindowsFull/Signal Lost Playtest.exe", "SignalLostPlaytest-Windows.zip", FullGameScenes, PlaytestVersion);

        public static void MacFullGameBatch() => Batch(MacFullGame);
        public static void WindowsFullGameBatch() => Batch(WindowsFullGame);

        // ---------- The release: Signal Lost Beta 1.0 (12-07, the course submission) ----------

        public const string ReleaseVersion = "1.0.0-beta";
        /// <summary>The release notes put next to the game in each zip (tools/release/README.txt, placeholders filled in).</summary>
        private const string ReleaseReadme = "../tools/release/README.txt";

        [MenuItem("Signal Lost/Build/Windows Beta 1.0 (release, .exe)")]
        public static void WindowsRelease() => Build(BuildTarget.StandaloneWindows64, "WindowsRelease/Signal Lost.exe", "SignalLost-Beta1.0-Windows-x64.zip", FullGameScenes, ReleaseVersion, true);

        [MenuItem("Signal Lost/Build/Mac Beta 1.0 (release)")]
        public static void MacRelease() => Build(BuildTarget.StandaloneOSX, "MacRelease/Signal Lost.app", "SignalLost-Beta1.0-Mac.zip", FullGameScenes, ReleaseVersion, true);

        public static void WindowsReleaseBatch() => Batch(WindowsRelease);
        public static void MacReleaseBatch() => Batch(MacRelease);

        private static void WriteReadme(string folder, BuildTarget target)
        {
            string text = File.ReadAllText(ReleaseReadme);
            string revision = Environment.GetEnvironmentVariable("SIGNAL_LOST_REVISION");
            bool windows = target == BuildTarget.StandaloneWindows64;
            text = text.Replace("{REVISION}", string.IsNullOrEmpty(revision) ? "(not recorded)" : revision)
                .Replace("{PLATFORM}", windows ? "Windows 64-bit" : "macOS")
                .Replace("{HOWTO}", windows
                    ? "1. Extract the entire ZIP to a folder. Do not run the game from inside the ZIP.\n" +
                      "2. Double-click \"Signal Lost.exe\".\n\n" +
                      "Keep \"Signal Lost.exe\", its \"Signal Lost_Data\" folder, UnityPlayer.dll,\n" +
                      "MonoBleedingEdge and the other supplied files together. Unity is not required."
                    : "1. Double-click the ZIP to extract it.\n" +
                      "2. Open \"Signal Lost.app\". Unity is not required.")
                .Replace("{UNSIGNED}", windows
                    ? "Windows SmartScreen may say \"Windows protected your PC\":\nchoose More info > Run anyway."
                    : "The first time, right-click the app and choose Open, then Open again.")
                .Replace("{SAVES}", windows
                    ? "  %USERPROFILE%\\AppData\\LocalLow\\Signal Lost\\Signal Lost\\"
                    : "  ~/Library/Application Support/Signal Lost/Signal Lost/  (Player.log: ~/Library/Logs/Signal Lost/Signal Lost/)");
            if (windows) text = text.Replace("\r\n", "\n").Replace("\n", "\r\n"); // Notepad-friendly
            File.WriteAllText(Path.Combine(folder, "README.txt"), text);
        }

        private static void Batch(Action build)
        {
            try
            {
                build();
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>The player settings every demo build uses (also saved to the project, so the editor shows them).</summary>
        public static void Configure() => Configure(Version);

        private static void Configure(string version)
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.companyName = "Signal Lost";
            PlayerSettings.bundleVersion = version;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.signallost.demo");
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
#if UNITY_EDITOR_OSX
            // Universal (Apple silicon and Intel Macs) when Burst's lipo tool can run. Some Unity 6000.6.2f1 installs ship
            // it without its executable bit; then the build is Apple silicon only until someone runs:
            //   chmod +x /Applications/Unity/Hub/Editor/6000.6.2f1/Unity.app/Contents/Resources/Burst/Client/bcl/hostmac/llvm-lipo
            bool universal = CanRun(Path.Combine(EditorApplication.applicationContentsPath, "Resources/Burst/Client/bcl/hostmac/llvm-lipo"));
            UnityEditor.OSXStandalone.UserBuildSettings.architecture = universal ? OSArchitecture.x64ARM64 : OSArchitecture.ARM64;
            if (!universal) Debug.LogWarning("Mac demo: building for Apple silicon only (Burst's llvm-lipo is not executable; see DemoBuild.cs).");
#endif
            AssetDatabase.SaveAssets();
        }

        private static void Build(BuildTarget target, string relativePath, string zipName, string[] scenes, string version, bool release = false)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                throw new InvalidOperationException($"{target} builds need its module: Unity Hub > Installs > 6000.6.2f1 > Add modules > " +
                                                    (target == BuildTarget.StandaloneOSX ? "Mac Build Support (Mono)." : "Windows Build Support (Mono)."));
            foreach (string scene in scenes)
                if (!File.Exists(scene)) throw new InvalidOperationException("Missing scene " + scene);
            Configure(version);

            string path = Path.Combine(Output, relativePath);
            string folder = Path.GetDirectoryName(path);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = target,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"{target} build {report.summary.result} with {report.summary.totalErrors} error(s).");

            // Unity's debug-symbol folder ("..._BackUpThisFolder_ButDontShipItWithYourGame") stays out of the zip.
            foreach (string backup in Directory.GetDirectories(folder, "*_BackUpThisFolder_ButDontShipItWithYourGame"))
                Directory.Delete(backup, true);
            if (release) WriteReadme(folder, target);
            string zip = Path.Combine(Output, zipName);
            if (File.Exists(zip)) File.Delete(zip);
            if (target == BuildTarget.StandaloneOSX && Application.platform == RuntimePlatform.OSXEditor)
                Run("/usr/bin/ditto", release
                    ? $"-c -k --sequesterRsrc \"{folder}\" \"{zip}\"" // the .app and the README
                    : $"-c -k --sequesterRsrc --keepParent \"{path}\" \"{zip}\""); // keeps the .app's permissions and links
            else
                ZipFile.CreateFromDirectory(folder, zip, System.IO.Compression.CompressionLevel.Optimal, false);
            Debug.Log($"DEMO_BUILD_DONE {target}: {Path.GetFullPath(path)} ({report.summary.totalSize / (1024 * 1024)} MB), zipped to {Path.GetFullPath(zip)}");
        }

        private static bool CanRun(string file)
        {
            if (!File.Exists(file)) return false;
            using Process test = Process.Start(new ProcessStartInfo("/bin/test", $"-x \"{file}\"") { UseShellExecute = false, CreateNoWindow = true });
            test.WaitForExit();
            return test.ExitCode == 0;
        }

        private static void Run(string file, string arguments)
        {
            using Process process = Process.Start(new ProcessStartInfo(file, arguments) { UseShellExecute = false, CreateNoWindow = true });
            process.WaitForExit();
            if (process.ExitCode != 0) throw new InvalidOperationException($"{file} failed ({process.ExitCode}).");
        }
    }
}
