using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace EscapeRoom.App.Editor
{
    public static class BlacksiteReleaseBuildTool
    {
        private const string OutputFolderName = "BLACKSITE09_Win64";
        private const string ExecutableFileName = "BLACKSITE09.exe";

        [MenuItem("Tools/EscapeRoom/Build Windows x64 Release (.exe)")]
        public static void BuildWindows64ReleaseMenu()
        {
            BuildWindows64ReleaseInternal(exitOnFailure: false);
        }

        public static void BuildWindows64ReleaseBatch()
        {
            BuildWindows64ReleaseInternal(exitOnFailure: true);
        }

        private static void BuildWindows64ReleaseInternal(bool exitOnFailure)
        {
            try
            {
                string[] scenes = EditorBuildSettings.scenes
                    .Where(s => s != null && s.enabled && !string.IsNullOrWhiteSpace(s.path))
                    .Select(s => s.path)
                    .ToArray();

                if (scenes.Length == 0)
                {
                    throw new InvalidOperationException("EditorBuildSettings has no enabled scenes.");
                }

                string assetsDir = Application.dataPath;
                VerifyStreamingAssets(assetsDir);

                string repoRoot = Path.GetFullPath(Path.Combine(assetsDir, "..", "..", ".."));
                string outputDir = Path.Combine(repoRoot, "Builds", OutputFolderName);
                Directory.CreateDirectory(outputDir);

                string outputExe = Path.Combine(outputDir, ExecutableFileName);
                Debug.Log($"[ReleaseBuild] Starting Windows x64 build -> {outputExe}");
                Debug.Log($"[ReleaseBuild] Scenes ({scenes.Length}): {string.Join(", ", scenes)}");

                BuildPlayerOptions options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = outputExe,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;

                Debug.Log($"[ReleaseBuild] Result={summary.result} | Size={summary.totalSize / (1024f * 1024f):F1} MB | Time={summary.totalTime.TotalSeconds:F1}s | Errors={summary.totalErrors} | Warnings={summary.totalWarnings}");

                if (summary.result != BuildResult.Succeeded)
                {
                    throw new InvalidOperationException($"Windows x64 build failed: {summary.result} (Errors={summary.totalErrors})");
                }

                Debug.Log($"[ReleaseBuild] SUCCESS: {outputExe}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ReleaseBuild] FAILED: {ex}");
                if (exitOnFailure)
                {
                    EditorApplication.Exit(1);
                }
            }
        }

        private static void VerifyStreamingAssets(string assetsDir)
        {
            string streamingDir = Path.Combine(assetsDir, "StreamingAssets");
            List<string> required = new List<string>
            {
                Path.Combine(streamingDir, "Config", "config.json"),
                Path.Combine(streamingDir, "Config", "game_text_vn.json")
            };

            for (int i = 1; i <= 10; i++)
            {
                required.Add(Path.Combine(streamingDir, "Levels", $"level_{i:00}.json"));
            }

            List<string> missing = required.Where(p => !File.Exists(p)).ToList();
            if (missing.Count > 0)
            {
                throw new FileNotFoundException($"Missing required StreamingAssets files:\n{string.Join("\n", missing)}");
            }

            Debug.Log($"[ReleaseBuild] Verified all {required.Count} StreamingAssets JSON files.");
        }
    }
}

