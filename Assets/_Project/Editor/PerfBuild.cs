using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Echoheart.EditorTools
{
    /// <summary>
    /// Builds the Windows Development Build used for the Phase 3 profiling evidence (see BuildPerfCapture and
    /// docs/phase3/final_report.md). Menu: Echoheart / Profiling. The same steps run when a command file
    /// (<c>Temp/perf.cmd</c> containing "switch" or "build") appears, so a script outside the editor can drive it.
    /// </summary>
    [InitializeOnLoad]
    public static class PerfBuild
    {
        private const string Scene = "Assets/_Project/Scenes/Echoheart_Final.unity";
        private const string Output = "Builds/Echoheart_Perf/Echoheart.exe";
        private const string CmdFile = "Temp/perf.cmd";
        private const string ResultFile = "Temp/perf.result";
        private static double _next;

        static PerfBuild() => EditorApplication.update += Poll;

        private static void Poll()
        {
            if (EditorApplication.timeSinceStartup < _next) return;
            _next = EditorApplication.timeSinceStartup + 2.0;
            if (!File.Exists(CmdFile) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlaying) return;
            string cmd = File.ReadAllText(CmdFile).Trim();
            File.Delete(CmdFile);
            if (cmd == "switch") SwitchToWindows();
            else if (cmd == "build") BuildPlayer();
        }

        [MenuItem("Echoheart/Profiling/Switch to Windows")]
        public static void SwitchToWindows()
        {
            bool ok = EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.Standalone, BuildTarget.StandaloneWindows64);
            File.WriteAllText(ResultFile, "switch requested ok=" + ok + " target=" + EditorUserBuildSettings.activeBuildTarget);
        }

        [MenuItem("Echoheart/Profiling/Build Windows profiling player")]
        public static void BuildPlayer()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
            {
                File.WriteAllText(ResultFile, "wrong target " + EditorUserBuildSettings.activeBuildTarget);
                return;
            }
            // Frame timing (CPU/GPU ms per frame) has to be switched on in the player; both settings are restored
            // afterwards so a profiling build does not change the project.
            bool oldStats = PlayerSettings.enableFrameTimingStats;
            bool oldDev = EditorUserBuildSettings.development;
            PlayerSettings.enableFrameTimingStats = true;
            // The recorder is compiled only with DEVELOPMENT_BUILD, which follows this editor flag.
            EditorUserBuildSettings.development = true;
            try
            {
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { Scene },
                    locationPathName = Output,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.Development,
                };
                BuildReport report = BuildPipeline.BuildPlayer(options);
                File.WriteAllText(ResultFile, "build " + report.summary.result + " errors " + report.summary.totalErrors +
                    " sizeMB " + (report.summary.totalSize / 1048576) + " time " + report.summary.totalTime);
            }
            finally
            {
                PlayerSettings.enableFrameTimingStats = oldStats;
                EditorUserBuildSettings.development = oldDev;
            }
        }
    }
}
