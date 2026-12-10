# Standalone profiling evidence (11 December 2026)

Measured on the Windows player built from `Echoheart_Final`, not in the Editor. Hardware: Intel Core i7-14650HX, NVIDIA GeForce
RTX 4060 Laptop GPU (Direct3D 12), 32 GB RAM, 1920 x 1080 windowed, quality level "PC", VSync off (`env.txt`).

**How.** A Development Build of the final scene (adds profiler counters) with `PerfCaptureRun`
(`Assets/_Project/Scripts/Testing/PerfCaptureRun.cs`, compiled only into Development Builds and only active with `-perfcapture`).
It starts a new game, turns on developer mode and god mode, teleports to six spots, waits 6 s, then samples every frame for 10 s:
frame time, CPU and GPU frame time (`FrameTimingManager`), draw calls, batches, SetPass calls, triangles, GC heap and
collections (`ProfilerRecorder`). The build is made by `Assets/_Project/Editor/PerfBuild.cs` (menu *Echoheart / Profiling*).

| File | What it is |
|---|---|
| `frames_run1_as_released.csv` | Every sampled frame, the released scene before the allocation fix (Development Build) |
| `frames_run2_repeat.csv` | A repeat of run 1, same settings |
| `frames_after_fix.csv` | Same capture after the cloth-banner allocation fix |
| `summary_all_runs.md` | Per-spot tables for all three runs |
| `ablation.md`, `ablation.png` | Which system the per-frame garbage comes from (each group switched off in turn) |
| `frametime.png`, `cpu_gpu.png`, `alloc_before_after.png` | Charts |
| `env.txt` | Machine and settings |

**Limits.** One machine; the Unity Editor was open and idle in the background; developer mode (god mode) was on; Development
Build profiler overhead is included; the browser build was not measured. The recorder's own CSV formatting adds a little to the
allocation figures, so "after fix" allocation is an upper bound for the game.
