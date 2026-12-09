# Performance on device (Milestone 5)

**Phone:** Samsung Galaxy S20 Ultra 5G (SM-G988B), Android, Vulkan.
**Build:** Development Build with Autoconnect Profiler, Unity 6000.6.7f1, Profiler connected over USB.
**Frame rate during both captures:** Unity's default on Android, 30 fps (33.3 ms budget). `targetFrameRate` was not changed between the two captures.
**Same moment, both times:** on the Skill Tree screen, tap the tree title (**"Tree >"**) to switch to another tree.

**Captured on the phone, not in the Editor.** In most screenshots below the Profiler's target menu reads *Play Mode*, because it had switched back by the time we took them, after the recording. Every frame in them was recorded from the phone. The Hierarchy has no `EditorLoop` row, and the render thread calls `GfxDeviceVK.Present` (Vulkan on Android), while our Editor runs on DirectX 12. Below, the Profiler is connected to the phone (`samsung_SM-G988B - Battle Forge`) during the "before" session. The "after" Timeline further down shows the same target.

![Before session: the Profiler connected to the phone](docs/performance/before-phone-connected.png)

## The problem: what the player sees

Every tap on the tree title made the Skill Tree hitch. The tap frame used all of its 33.3 ms on the main thread and went past the budget, so the previous picture stayed on screen for an extra refresh. On this fast phone that is one late frame. A weaker phone does the same work more slowly, so the hitch gets longer.

## The cause

`SkillTreeView.Render` called `SkillGraphRenderer.Build` every time the shown tree changed. `Build` destroyed the whole map of the previous tree and created the next one from scratch, even if the player had already seen it. In the Profiler (Hierarchy, frame 8620), one tap created **86 GameObjects**, made **247 `AddComponent` calls** and woke **28 TextMeshPro labels**:

- `EventSystem.Update` (the tap handler) took **25.5 ms**: `GameObject.AddComponent` 10.4 ms and `TransformHandle.SetParent` 7.3 ms.
- The frame allocated **453.8 KB** of garbage. The Lesson 5 target is 0 B while playing.

The other numbers from the same capture were healthy: 13 draw calls and 7 SetPass calls. Textures used 46.9 MB (54 textures).

## The fix

Commit `9e2f644` (`perf(skills): build each skill tree once and reuse it when switching trees`):

- `SkillTreeView` keeps one `SkillGraphRenderer` per tree in a `Dictionary`.
- A tree is built **the first time** it is shown. After that, switching trees only hides the old graph and shows the stored one with `SetActive` (`Hide()` / `Show()`), with no `Destroy` and no new objects. This is the reuse idea behind object pooling in Lesson 5.
- When a tree's data changes in the Editor (`DefinitionRevision`), that tree is still rebuilt, as before. All tests pass: EditMode 107/107, PlayMode 1/1.

## Before and after

Same phone, same moment (a tap on "Tree >"), same tool (Profiler, CPU Usage, Hierarchy).

| Tap on "Tree >" | Before (frame 8620) | After (frame 1125) | Change |
|---|---|---|---|
| Main-thread work in the frame | **33.0 ms**, no idle time, over the 33.3 ms budget | **11.1 ms**, then 21.4 ms idle (`WaitForTargetFPS`) | −66% |
| Tap handler (`EventSystem.Update`) | **25.5 ms** | **3.2 ms** (`GameObject.Activate` 1.9 ms) | −87% |
| GC Alloc in the frame | **453.8 KB** | **11.3 KB** | −97% |
| Objects created by the tap | 86 GameObjects, 247 components, 28 TMP labels | none, the stored tree is shown again | — |

**Before:** one tap = 25.5 ms in `EventSystem.Update` and 453.8 KB of garbage.

![Before: Timeline of the tap frame](docs/performance/before-timeline.jpg)
![Before: Hierarchy of the tap frame, GC Alloc](docs/performance/before-hierarchy.jpg)

**After:** the same tap = 3.2 ms and 11.3 KB; the rest of the frame is waiting for the next refresh.

![After: Timeline of the tap frame](docs/performance/after-timeline.jpg)
![After: Hierarchy of the tap frame, GC Alloc](docs/performance/after-hierarchy.jpg)

More "before" captures: [Capture Highlights](docs/performance/before-highlights.jpg) · [Memory](docs/performance/before-memory.jpg) · [Rendering](docs/performance/before-rendering.jpg)

**What did not change.** The first time each tree appears it is still built once. In the "after" capture, the first visit to the 3-skill Swordsman tree (frame 665) took 11.4 ms in `EventSystem.Update` and allocated 124.7 KB. Opening the Skill Tree for the first time after launch (frame 321) took 71.8 ms, because it also builds the panel and sets up TextMeshPro for the first time. The "before" capture started after that first opening, so this frame has nothing to be compared with. The trees we already built stay in memory: three small graphs.

**Next candidate (not fixed).** Later in the same capture, a tap in the battle flow (frame 1434) took 15.9 ms in `EventSystem.Update`. Almost all of that time was the handler's own code, with no deeper markers. We have not checked yet where that time goes.

## Textures for Android

Commit `786cb1e`. Every sprite in `Assets/imges` now has an **Android override** with ASTC compression (Adaptive Scalable Texture Compression, a format the phone's GPU reads directly). Each sprite also has a **Max Size** close to its size on screen and keeps **mipmaps off**, as 2D sprites should. Read/Write stays off.

The three biggest textures in the game:

| Texture | Pixels | Max Size | Android format | Mipmaps | Memory on Android |
|---|---|---|---|---|---|
| `bg_battle.jpg` | 1080×1920 | 2048 | ASTC 6×6 | off | **0.9 MB** (Inspector). Uncompressed RGBA32 would be 7.9 MB |
| `bg.jpg` | 1080×1920 | 2048 | ASTC 6×6 | off | 0.9 MB, the same size and format |
| `vignette_edges.png` | 540×960 | 1024 | ASTC 6×6 | off | about 0.2 MB (calculated). Uncompressed RGBA32 would be 2.0 MB |

Buttons such as `btn_win.png` (984×474, Max Size 1024) and the 256×256 icons (Max Size 256; most of them used to be 2048) use **ASTC 4×4**. That keeps the UI and its lettering sharp. The six screen mockups in `Assets/imges` (941×1672) are design references that no scene uses, so they are not in the build. They got the same ASTC override anyway.

![Android override for bg_battle: ASTC 6x6, Max Size 2048](docs/performance/textures-android-override.jpg)
![bg_battle on Android: 1080x1920, ASTC 6x6, 0.9 MB](docs/performance/textures-bg-battle-astc.jpg)

## Frame rate

The game sets `Application.targetFrameRate` on purpose at startup. The chosen value and the reason are recorded in [DECISIONS.md](DECISIONS.md).
