using System.IO;
using UnityEditor;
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
}
