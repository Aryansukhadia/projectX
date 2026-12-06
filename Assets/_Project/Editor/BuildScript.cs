using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ProjectX.EditorTools
{
    /// <summary>
    /// WebGL build for the browser. Also the CI entry point:
    /// Unity -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod ProjectX.EditorTools.BuildScript.BuildWebGL
    /// </summary>
    public static class BuildScript
    {
        public const string OutputPath = "Build/WebGL";

        [MenuItem("ProjectX/Build WebGL")]
        public static void BuildWebGL()
        {
            ApplyWebSettings();

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) throw new InvalidOperationException("No scenes in the build list. Run ProjectX/Rebuild Everything first.");

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            long bytes = Directory.Exists(OutputPath)
                ? Directory.GetFiles(OutputPath, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length)
                : 0;
            Debug.Log($"[BuildScript] WebGL build {summary.result}: {bytes / (1024f * 1024f):F1} MB on disk, {summary.totalErrors} errors, {summary.totalTime}.");
            if (summary.result != BuildResult.Succeeded)
            {
                if (Application.isBatchMode) EditorApplication.Exit(1);
                throw new BuildFailedException("WebGL build failed.");
            }
        }

        /// <summary>Settings that keep the download small and let the build run from any static host.</summary>
        public static void ApplyWebSettings()
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            // Lets hosts that do not send Content-Encoding headers (GitHub Pages, python http.server) serve the build.
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            PlayerSettings.WebGL.template = "PROJECT:ProjectX";
            PlayerSettings.runInBackground = false;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.colorSpace = ColorSpace.Linear;
        }
    }
}
