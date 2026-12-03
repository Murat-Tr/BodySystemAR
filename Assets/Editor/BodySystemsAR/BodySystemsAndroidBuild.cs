using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BodySystemsAR.EditorTools
{
    /// <summary>
    /// Builds the existing Android player with the current package id and signing settings.
    /// </summary>
    public static class BodySystemsAndroidBuild
    {
        [MenuItem("BodySystemsAR/Build Android APK")]
        public static void BuildFromMenu()
        {
            string result = BuildWithToolLinks();
            string root = Directory.GetParent(Application.dataPath).FullName;
            File.WriteAllText(Path.Combine(root, "Temp", "android-build-result.txt"), result);
            Debug.Log("BodySystemsAR apk " + result);
        }

        public static void Build()
        {
            string root = Directory.GetParent(Application.dataPath).FullName;
            Directory.CreateDirectory(Path.Combine(root, "Temp"));
            try
            {
                string audit = BodySystemsTrackingAudit.Run();
                File.WriteAllText(Path.Combine(root, "Temp", "tracking-audit.txt"), audit);
            }
            catch (System.Exception exception)
            {
                File.WriteAllText(Path.Combine(root, "Temp", "tracking-audit.txt"), exception.ToString());
            }

            string result = BuildWithToolLinks();
            File.WriteAllText(Path.Combine(root, "Temp", "android-build-result.txt"), result);
            Debug.Log("BodySystemsAR apk " + result);
            EditorApplication.Exit(result.StartsWith("Succeeded") ? 0 : 1);
        }

        /// <summary>
        /// The bundled SDK batch file breaks when the editor path contains parentheses.
        /// Junctions without parentheses are used for this build, then the previous tool paths are restored.
        /// </summary>
        static string BuildWithToolLinks()
        {
            string previousJdk = UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath;
            string previousSdk = UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath;
            string previousNdk = UnityEditor.Android.AndroidExternalToolsSettings.ndkRootPath;
            bool linked = false;
            try
            {
                linked = PointToolsAtJunctions();
                return BuildApk();
            }
            finally
            {
                if (linked)
                {
                    UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath = previousJdk;
                    UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath = previousSdk;
                    UnityEditor.Android.AndroidExternalToolsSettings.ndkRootPath = previousNdk;
                }
            }
        }

        static bool PointToolsAtJunctions()
        {
            string player = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines", "AndroidPlayer");
            string jdk = Path.Combine(player, "OpenJDK");
            string sdk = Path.Combine(player, "SDK");
            string ndk = Path.Combine(player, "NDK");
            if (jdk.IndexOf('(') < 0 && sdk.IndexOf('(') < 0 && ndk.IndexOf('(') < 0)
                return false;

            string root = @"D:\GeoARBuildTools";
            Directory.CreateDirectory(root);
            EnsureJunction(Path.Combine(root, "jdk"), jdk);
            EnsureJunction(Path.Combine(root, "sdk"), sdk);
            EnsureJunction(Path.Combine(root, "ndk"), ndk);
            UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath = Path.Combine(root, "jdk");
            UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath = Path.Combine(root, "sdk");
            UnityEditor.Android.AndroidExternalToolsSettings.ndkRootPath = Path.Combine(root, "ndk");
            return true;
        }

        static void EnsureJunction(string link, string target)
        {
            if (Directory.Exists(link))
                return;
            var start = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = "/c mklink /J \"" + link + "\" \"" + target + "\"",
                CreateNoWindow = true,
                UseShellExecute = false
            };
            System.Diagnostics.Process process = System.Diagnostics.Process.Start(start);
            process.WaitForExit();
            if (!Directory.Exists(link))
                throw new System.IO.DirectoryNotFoundException("Could not link " + link);
        }

        public static string BuildApk()
        {
            string directory = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds");
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "BodySystemsAR.apk");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/GeoAR_MainScene.unity" },
                locationPathName = path,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            return report.summary.result + " " + path;
        }
    }

    /// <summary>
    /// The player sensor setting can still emit fullUser for a three-orientation set.
    /// fullUser stays portrait while the phone's rotation lock is on.
    /// fullSensor follows the sensor, and the player still rejects upside-down.
    /// configChanges keeps the activity alive so Vuforia tracking is not restarted.
    /// </summary>
    public sealed class BodySystemsOrientationManifest : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 1000;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string gradle = Directory.GetParent(path).FullName;
            string[] manifests = Directory.GetFiles(gradle, "AndroidManifest.xml", SearchOption.AllDirectories);
            string project = Directory.GetParent(Application.dataPath).FullName;
            string logPath = Path.Combine(project, "Temp", "orientation-manifest.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(logPath));
            var lines = new List<string>();
            for (int i = 0; i < manifests.Length; i++)
            {
                if (!manifests[i].Contains("src" + Path.DirectorySeparatorChar + "main"))
                    continue;
                lines.Add(Patch(manifests[i]));
            }

            File.WriteAllText(logPath, string.Join("\n", lines.ToArray()));
        }

        static string Patch(string manifestPath)
        {
            string text = File.ReadAllText(manifestPath);
            if (text.IndexOf("UnityPlayerGameActivity", System.StringComparison.Ordinal) < 0)
                return manifestPath + " skipped";

            Match orientation = Regex.Match(text, "android:screenOrientation=\"([^\"]*)\"");
            string before = orientation.Success ? orientation.Groups[1].Value : "missing";
            if (orientation.Success && before != "fullSensor")
            {
                text = text.Replace(
                    "android:screenOrientation=\"" + before + "\"",
                    "android:screenOrientation=\"fullSensor\"");
            }

            Match changes = Regex.Match(text, "android:configChanges=\"([^\"]*)\"");
            if (changes.Success)
            {
                string[] required = { "keyboardHidden", "orientation", "screenLayout", "uiMode", "screenSize", "smallestScreenSize" };
                var tokens = new HashSet<string>(changes.Groups[1].Value.Split('|'));
                bool grew = false;
                for (int i = 0; i < required.Length; i++)
                {
                    if (tokens.Add(required[i]))
                        grew = true;
                }

                if (grew)
                {
                    text = text.Replace(
                        "android:configChanges=\"" + changes.Groups[1].Value + "\"",
                        "android:configChanges=\"" + string.Join("|", tokens) + "\"");
                }
            }

            File.WriteAllText(manifestPath, text);
            return manifestPath + " orientation=" + before + "->fullSensor";
        }
    }
}
