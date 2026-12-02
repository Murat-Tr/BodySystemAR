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
        public static void Build()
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
            Debug.Log("BodySystemsAR apk " + report.summary.result + " " + path);
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
