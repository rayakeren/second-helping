using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SecondHelping.EditorTools
{
    // Builds the game for the browser into Builds/WebGL, ready to zip for itch.io.
    // Batch mode: Unity.exe -batchmode -quit -buildTarget WebGL -projectPath <project>
    //             -executeMethod SecondHelping.EditorTools.WebGLBuilder.Build
    public static class WebGLBuilder
    {
        const string OutputFolder = "Builds/WebGL";

        [MenuItem("Tools/Second Helping/Build WebGL")]
        public static void Build()
        {
            // 16:9 page size to match the 1920x1080 UI reference resolution.
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            // itch.io serves files without Content-Encoding headers, so the build
            // must be able to decompress itself in the browser.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputFolder,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            });

            var summary = report.summary;
            Debug.Log($"WebGL build {summary.result}: {summary.totalSize / (1024f * 1024f):F1} MB, " +
                      $"{summary.totalErrors} errors, {summary.totalTime:mm\\:ss}, at {Path.GetFullPath(OutputFolder)}");
            if (Application.isBatchMode)
                EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
