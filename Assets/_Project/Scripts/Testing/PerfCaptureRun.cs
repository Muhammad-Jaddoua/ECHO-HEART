#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using Echoheart.Core;
using Echoheart.UI;
using Echoheart.World;
using Unity.Profiling;
using UnityEngine;

namespace Echoheart.Testing
{
    /// <summary>
    /// Records frame cost and rendering counters in a standalone Development Build, for the Phase 3 performance report.
    /// Does nothing unless the player is started with <c>-perfcapture</c>. It starts a new game, turns on developer mode
    /// (god mode), visits the same spots as the Editor measurements, samples every frame and writes a CSV before quitting.
    /// Compiled out of release builds, so the shipped game does not contain it.
    /// </summary>
    public sealed class PerfCaptureRun : MonoBehaviour
    {
        private static readonly string[] Spots = { "Start meadow", "Amber forest", "Knight arena", "Fire dungeon", "Ice cave", "Lake gate" };

        private float _seconds = 10f;
        private string _out;
        private bool _uncapped;
        private StreamWriter _csv;

        private ProfilerRecorder _drawCalls, _batches, _setPass, _triangles, _vertices, _gcUsed, _totalUsed, _mainThread;
        private readonly FrameTiming[] _timing = new FrameTiming[1];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            Debug.Log("[PerfCapture] boot, args: " + string.Join(" ", Environment.GetCommandLineArgs()));
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-perfcapture") < 0) return;
            var go = new GameObject("PerfCaptureRun");
            DontDestroyOnLoad(go);
            go.AddComponent<PerfCaptureRun>();
        }

        private static string Arg(string name, string fallback)
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
        }

        private IEnumerator Start()
        {
            Debug.Log("[PerfCapture] start");
            _out = Arg("-perfout", Application.persistentDataPath);
            float.TryParse(Arg("-perfsecs", "10"), NumberStyles.Float, CultureInfo.InvariantCulture, out _seconds);
            _uncapped = Array.IndexOf(Environment.GetCommandLineArgs(), "-perfuncapped") >= 0;
            if (_uncapped)
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
            }
            Directory.CreateDirectory(_out);

            _drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            _batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            _setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            _triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            _vertices = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Vertices Count");
            _gcUsed = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Used Memory");
            _totalUsed = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            _mainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1);

            File.WriteAllText(Path.Combine(_out, "env.txt"),
                "unity=" + Application.unityVersion + "\ncpu=" + SystemInfo.processorType + "\ngpu=" + SystemInfo.graphicsDeviceName +
                "\napi=" + SystemInfo.graphicsDeviceType + "\nramMB=" + SystemInfo.systemMemorySize + "\nvramMB=" + SystemInfo.graphicsMemorySize +
                "\nresolution=" + Screen.width + "x" + Screen.height + "\nquality=" + QualitySettings.names[QualitySettings.GetQualityLevel()] +
                "\nvsyncCount=" + QualitySettings.vSyncCount + "\ntargetFrameRate=" + Application.targetFrameRate +
                "\nuncapped=" + _uncapped + "\nseconds=" + _seconds.ToString(CultureInfo.InvariantCulture) + "\n");

            _csv = new StreamWriter(Path.Combine(_out, "frames.csv"), false, Encoding.UTF8);
            _csv.WriteLine("spot,t,dt_ms,cpu_ms,gpu_ms,main_ms,draw_calls,batches,setpass,triangles,vertices,gc_used_mb,total_used_mb,gc_collections");

            SessionFlowV13 flow = null;
            float give = Time.realtimeSinceStartup + 30f;
            while (flow == null && Time.realtimeSinceStartup < give) { flow = FindFirstObjectByType<SessionFlowV13>(); yield return null; }
            if (flow == null) { Finish("no session flow"); yield break; }
            yield return new WaitForSecondsRealtime(2f);

            flow.StartNewGame();
            give = Time.realtimeSinceStartup + 30f;
            while (flow.State != GameState.Playing && Time.realtimeSinceStartup < give) yield return null;
            if (flow.State != GameState.Playing) { Finish("game never reached Playing"); yield break; }

            Merged5Dev dev = Merged5Dev.Current;
            if (dev == null) { Finish("no developer mode"); yield break; }
            dev.SetOn(true);
            if (!dev.God) dev.ToggleGod(); // bosses must not end the capture
            yield return new WaitForSecondsRealtime(3f);

            // Ablation switch: turn off every behaviour whose type name contains one of the comma-separated tokens, to find
            // which system a measured cost (for example per-frame allocation) comes from.
            string disable = Arg("-perfdisable", "");
            if (disable.Length > 0)
            {
                int off = 0;
                string log = "";
                foreach (string token in disable.Split(','))
                    foreach (MonoBehaviour b in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                        if (b != null && b != this && b.enabled && b.GetType().FullName.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            b.enabled = false;
                            off++;
                            log += b.GetType().Name + ";";
                        }
                File.WriteAllText(Path.Combine(_out, "disabled.txt"), off + " behaviours disabled: " + log);
            }

            string only = Arg("-perfspots", "");
            foreach (string spot in Spots)
            {
                if (only.Length > 0 && Array.IndexOf(only.Split(','), spot) < 0) continue;
                int guard = 0;
                while (dev.SpotName != spot && guard++ < 12) dev.CycleSpot(1);
                dev.TeleportNow();
                yield return new WaitForSecondsRealtime(6f); // let streaming, grass batches and the guardian settle
                yield return Sample(spot);
            }
            Finish("ok");
        }

        private IEnumerator Sample(string spot)
        {
            int gc0 = GC.CollectionCount(0);
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < _seconds)
            {
                yield return null;
                FrameTimingManager.CaptureFrameTimings();
                uint got = FrameTimingManager.GetLatestTimings(1, _timing);
                double cpu = got > 0 ? _timing[0].cpuFrameTime : 0.0;
                double gpu = got > 0 ? _timing[0].gpuFrameTime : 0.0;
                _csv.WriteLine(string.Join(",", spot, (Time.realtimeSinceStartup - t0).ToString("0.000", CultureInfo.InvariantCulture),
                    (Time.unscaledDeltaTime * 1000f).ToString("0.000", CultureInfo.InvariantCulture),
                    cpu.ToString("0.000", CultureInfo.InvariantCulture), gpu.ToString("0.000", CultureInfo.InvariantCulture),
                    (_mainThread.Valid ? _mainThread.LastValue / 1e6 : 0.0).ToString("0.000", CultureInfo.InvariantCulture),
                    _drawCalls.LastValue, _batches.LastValue, _setPass.LastValue, _triangles.LastValue, _vertices.LastValue,
                    (_gcUsed.LastValue / 1048576.0).ToString("0.00", CultureInfo.InvariantCulture),
                    (_totalUsed.LastValue / 1048576.0).ToString("0.00", CultureInfo.InvariantCulture), GC.CollectionCount(0) - gc0));
            }
            _csv.Flush();
        }

        private void Finish(string status)
        {
            _csv?.Flush();
            _csv?.Dispose();
            File.WriteAllText(Path.Combine(_out, "status.txt"), status);
            Application.Quit();
        }
    }
}
#endif
