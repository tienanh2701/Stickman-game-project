using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace StickmanBeatEmUp.EditorTools
{
    /// <summary>
    /// Clean-Room standalone build utility for MULTI-DIMENSIONS STICKMAN.
    /// Outputs executable artifacts strictly OUTSIDE the Unity project folder so
    /// no compiled binaries or release directories ever pollute the Git repository
    /// (enforced by Tier1_AssetAndHygieneTests.F11_T1).
    /// </summary>
    public static class CleanRoomBuildTool
    {
        private const string DefaultExecutableName = "MULTI-DIMENSIONS STICKMAN.exe";
        private static readonly string[] FallbackScenes =
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/Stickman_DemoScene.unity",
            "Assets/Scenes/CharacterSelectScene.unity"
        };

        [MenuItem("Tools/Stickman/Build Windows 64-bit (Clean-Room)")]
        public static void BuildWindows64Menu()
        {
            string defaultExe = ResolveDefaultOutputPath();
            ExecuteWindows64Build(defaultExe, exitBatchOnComplete: false);
        }

        /// <summary>
        /// CLI entrypoint for headless batchmode builds:
        /// Unity.exe -batchmode -quit -projectPath "..." -executeMethod StickmanBeatEmUp.EditorTools.CleanRoomBuildTool.BuildWindows64 -buildOutput "..."
        /// </summary>
        public static void BuildWindows64()
        {
            string requestedOutput = ParseCommandLineArg("-buildOutput");
            string outputExePath = string.IsNullOrWhiteSpace(requestedOutput)
                ? ResolveDefaultOutputPath()
                : NormalizeRequestedExecutablePath(requestedOutput);

            ExecuteWindows64Build(outputExePath, exitBatchOnComplete: Application.isBatchMode);
        }

        private static void ExecuteWindows64Build(string outputExePath, bool exitBatchOnComplete)
        {
            try
            {
                string projectRoot = GetProjectRootFullPath();
                string fullExePath = Path.GetFullPath(outputExePath);
                ValidateCleanRoomOutputPath(projectRoot, fullExePath);

                string outputDir = Path.GetDirectoryName(fullExePath);
                if (string.IsNullOrEmpty(outputDir))
                {
                    throw new InvalidOperationException($"Invalid build output directory for '{fullExePath}'.");
                }

                Directory.CreateDirectory(outputDir);

                string[] enabledScenes = ResolveBuildScenes();
                if (enabledScenes.Length == 0)
                {
                    throw new InvalidOperationException("No build scenes found in EditorBuildSettings or fallback list.");
                }

                Debug.Log($"[CleanRoomBuildTool] Starting StandaloneWindows64 build -> {fullExePath}");
                Debug.Log($"[CleanRoomBuildTool] Scenes ({enabledScenes.Length}): {string.Join(", ", enabledScenes)}");

                var options = new BuildPlayerOptions
                {
                    scenes = enabledScenes,
                    locationPathName = fullExePath,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;

                if (summary.result != BuildResult.Succeeded)
                {
                    Debug.LogError(
                        $"[CleanRoomBuildTool] Build FAILED: result={summary.result}, errors={summary.totalErrors}, warnings={summary.totalWarnings}");
                    if (exitBatchOnComplete)
                    {
                        EditorApplication.Exit(1);
                    }
                    return;
                }

                int stagedSpriteCount = CopyRuntimeSpritesToBuildStreamingAssets(projectRoot, fullExePath);

                Debug.Log(
                    $"[CleanRoomBuildTool] Build SUCCEEDED: path={summary.outputPath}, size={summary.totalSize / (1024f * 1024f):F2} MB, time={summary.totalTime.TotalSeconds:F1}s, errors={summary.totalErrors}, stagedRuntimePngs={stagedSpriteCount}");

                if (exitBatchOnComplete)
                {
                    EditorApplication.Exit(0);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CleanRoomBuildTool] Clean-Room build aborted: {ex.Message}\n{ex.StackTrace}");
                if (exitBatchOnComplete)
                {
                    EditorApplication.Exit(1);
                }
                else
                {
                    throw;
                }
            }
        }

        private static string GetProjectRootFullPath()
        {
            string assetsDir = Application.dataPath;
            string root = Directory.GetParent(assetsDir)?.FullName ?? assetsDir;
            return Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        private static string ResolveDefaultOutputPath()
        {
            string projectRoot = GetProjectRootFullPath();
            return Path.GetFullPath(Path.Combine(
                projectRoot,
                "..",
                "BuildOutput",
                "MULTI-DIMENSIONS_STICKMAN_Win64",
                DefaultExecutableName));
        }

        private static string NormalizeRequestedExecutablePath(string requested)
        {
            string trimmed = requested.Trim().Trim('"');
            string full = Path.GetFullPath(trimmed);
            if (!full.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                full = Path.Combine(full, DefaultExecutableName);
            }
            return full;
        }

        private static void ValidateCleanRoomOutputPath(string projectRoot, string fullExePath)
        {
            string prefix = projectRoot + Path.DirectorySeparatorChar;
            if (fullExePath.Equals(projectRoot, StringComparison.OrdinalIgnoreCase) ||
                fullExePath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Clean-Room policy violation: build output '{fullExePath}' must stay OUTSIDE the Unity project folder '{projectRoot}' (never inside Releases/ or Assets/).");
            }
        }

        private static string[] ResolveBuildScenes()
        {
            string[] configured = EditorBuildSettings.scenes
                .Where(s => s.enabled && !string.IsNullOrWhiteSpace(s.path) && File.Exists(s.path))
                .Select(s => s.path)
                .ToArray();

            if (configured.Length >= FallbackScenes.Length)
            {
                return configured;
            }

            return FallbackScenes.Where(File.Exists).ToArray();
        }

        private static int CopyRuntimeSpritesToBuildStreamingAssets(string projectRoot, string fullExePath)
        {
            string exeDir = Path.GetDirectoryName(fullExePath);
            string dataFolderName = Path.GetFileNameWithoutExtension(fullExePath) + "_Data";
            string destSpritesRoot = Path.Combine(exeDir, dataFolderName, "StreamingAssets", "Sprites");
            string srcSpritesRoot = Path.Combine(projectRoot, "Assets", "Sprites");

            int copiedCount = 0;
            string[] runtimeSubfolders =
            {
                Path.Combine("Combat", "Skills"),
                Path.Combine("Maps", "Layers"),
                "VFX",
                "UI"
            };

            for (int i = 0; i < runtimeSubfolders.Length; i++)
            {
                string srcDir = Path.Combine(srcSpritesRoot, runtimeSubfolders[i]);
                if (!Directory.Exists(srcDir)) continue;

                string destDir = Path.Combine(destSpritesRoot, runtimeSubfolders[i]);
                string[] pngFiles = Directory.GetFiles(srcDir, "*.png", SearchOption.AllDirectories);
                for (int p = 0; p < pngFiles.Length; p++)
                {
                    string srcFile = pngFiles[p];
                    string relPath = Path.GetRelativePath(srcDir, srcFile);
                    string destFile = Path.Combine(destDir, relPath);
                    string destFileDir = Path.GetDirectoryName(destFile);
                    if (!string.IsNullOrEmpty(destFileDir))
                    {
                        Directory.CreateDirectory(destFileDir);
                    }
                    File.Copy(srcFile, destFile, overwrite: true);
                    copiedCount++;
                }
            }

            string shieldSrc = Path.Combine(srcSpritesRoot, "Combat", "FX_BlockShield_Cyan.png");
            if (File.Exists(shieldSrc))
            {
                string shieldDestDir = Path.Combine(destSpritesRoot, "Combat");
                Directory.CreateDirectory(shieldDestDir);
                File.Copy(shieldSrc, Path.Combine(shieldDestDir, "FX_BlockShield_Cyan.png"), overwrite: true);
                copiedCount++;
            }

            return copiedCount;
        }

        private static string ParseCommandLineArg(string key)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }
            return null;
        }
    }
}
