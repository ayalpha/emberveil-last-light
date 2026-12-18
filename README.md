# Emberveil: Last Light

*One grove. Two hands. The last light in a world of rifts.*

An original fantasy arena-defense prototype for **PICO OS 6**, built with Unity
and the official PICO Unity SDK. You are the final warden of a moonlit grove.
Aim with your right hand and pinch to cast runic bolts. Hold a left-hand pinch
to raise a protective ward. Survive three waves and defeat the Hollow Regent.

The visual direction is a compact, premium XR vertical slice: dark ruins,
cyan runes, gold embers, a crowned boss, positional sound, and a clear view of
incoming attacks. All gameplay stays in a forward-facing arena with no forced
locomotion, camera shake, or artificial head movement.

> **Current status:** Source prototype. The complete arena loop, PICO hand
> input, world-space UI, procedural visuals, and synthesized sound are
> implemented in code. The engine-independent rules pass 101 checks. Unity
> package import, full Editor compilation, visual playtesting, APK generation,
> and emulator/device behavior remain unverified because Unity is not installed
> in the development environment. No APK or captured gameplay is included yet.

## What is implemented

- **Two-hand combat:** PICO hand aim poses drive right-hand bolt casting and
  left-hand ward activation. Each cast requires a fresh pinch; held gestures
  cannot fire repeatedly or on tracking reacquisition.
- **Three escalating waves:** four, six, then eight enemies. The final wave
  includes the Hollow Regent, a twelve-hit boss that changes color and attacks
  faster after losing half its health.
- **A resource decision:** the Last Light has five health points. The ward holds
  three charges, spends one per blocked attack, and regenerates while lowered.
  During the three-second break between waves, it automatically recharges at
  one charge per second. The countdown shows when this recovery is happening.
- **Scoring and replay:** kills build a combo, missed casts and damage break it,
  and the scene has explicit victory, defeat, and replay states. Combat actors
  are cleared between waves and runs.
- **A spatial arena:** tracked head pose, PICO hand-ray aiming, world-space
  health/ward/score/boss displays, a start/replay rune, and a visible aim ray.
- **Readable combat timing:** every incoming bolt gets a pulsing ground telegraph.
  The Hollow Regent uses a larger gold warning and a faster cast cadence after
  its enrage threshold, while the world-space message calls out when to raise
  the ward.
- **An authored visual palette:** a procedural stone arena, standing stones,
  ash trees, three rifts, a moon, runic rings, bolt trails, and impact sparks.
  Custom shaders are shipped in Resources with XR stereo/instancing macros.
- **Original sound:** synthesized casting, impact, ward, wave, and ambient clips.
  Combat effects use positional Unity AudioSources. There are no external music
  files or paid asset dependencies.
- **Tracking/focus handling:** combat simulation pauses when right-hand/head
  tracking or app focus is unavailable. Input must be released after a tracking
  reset. Desktop mouse controls provide an Editor testing path.

## Run in the Editor

1. Clone `https://github.com/ayalpha/emberveil-last-light.git`.
2. Open the repository as a project in **Unity 6.6 / 6000.6.12f1**. Use the
   built-in render pipeline. Let the packages finish resolving/importing.
3. Open `Assets/Scenes/EmberveilArena.unity` and enter Play mode.
4. Press **Enter** to begin. Aim with the mouse, click the left button to cast,
   and hold the right button to raise the ward. Press Enter after a result to
   replay. You can also click the visible rune to begin or replay.

Desktop controls exercise the combat loop. PICO hand/head tracking requires
the native Android build and a compatible runtime; it is not simulated by the
mouse path.

## PICO integration and build

The project uses the current OS 6 SDK namespace **`ByteDance.PICO.XR`** and
`com.bytedance.pico.xr` **6.3.2**, pinned to official public SDK commit
[`a4010e79840d27b66e1dc564784217f7a1ea6654`](https://github.com/Pico-Developer/PICO-Unity-SDK/tree/a4010e79840d27b66e1dc564784217f7a1ea6654/XR).
Unity XR/Input package versions and the provider configuration follow the
[official PICOXR template](https://github.com/Pico-Developer/PICO-Unity-Project-Templates/tree/efae9a630179730a8b3bd52aaa3e569f7b19a23d/PICOXR).

- **Mode:** native XR / Full Space. This is an immersive virtual grove.
- **Loader:** the saved Android XR settings select `PXR_Loader` and are
  registered in `ProjectSettings/EditorBuildSettings.asset`.
- **Hands:** `Assets/Resources/PXR_ProjectSetting.asset` enables hand tracking.
  `PicoHands.cs` calls `PXR_HandTracking.GetAimState` for both hands, validates
  computed/ray flags, converts PICO poses, and reads index-pinch state.
- **Head:** the main camera is a child of `PXR_Manager` and follows the HMD pose.
  Floor tracking is requested; a consistent height offset is used otherwise.
- **Assets:** the scene generates its meshes at runtime. Custom shaders live in
  Resources so builds retain them; `Assets/link.xml` retains primitive engine
  components needed by runtime generation.

To build, install Unity's **Android Build Support, SDK, NDK, and OpenJDK** and
activate an eligible Unity license. In the Editor choose **Emberveil → Build
Android APK**. The output target is `Builds/Emberveil-Last-Light.apk`.

For a batch build from PowerShell, replace the Editor path as needed:

```powershell
New-Item -ItemType Directory -Force 'F:\New Developemnts\Emberveil\Builds' | Out-Null
& 'C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe' `
  -batchmode -quit -projectPath 'F:\New Developemnts\Emberveil' `
  -buildTarget Android -executeMethod Emberveil.Editor.BuildEmberveil.BuildAndroid `
  -logFile 'F:\New Developemnts\Emberveil\Builds\unity-build.log'
```

The build helper selects ARM64, IL2CPP, and Android API 29 minimum, matching the
PICOXR template target. Confirm emulator ABI support before building for a
specific emulator image. Once installed on PICO OS 6, enable hand tracking,
face the grove, open both hands, aim at the gold rune with the right hand, and
pinch to start. These device steps still need runtime verification.

## Verify the rules and project

On Windows with Node.js and the .NET Framework C# compiler:

```powershell
node tools/test-rules.mjs
node tools/verify-project.mjs
```

`CSC_PATH` can point the rule runner at another compatible C# compiler. The
rule checks cover spawn budgets, wave progression, the boss spawn, scoring,
shot accounting, shield exhaustion/recharge, terminal states, replay, and
tracking recovery. The project check validates local asset GUIDs, scene
binding, shader inclusion, PICO configuration, and source/commit prerequisites.
Neither command represents a Unity import, Android build, or device playtest.

## Source map

| Source | Responsibility |
| --- | --- |
| `Assets/Scripts/RunState.cs` | Engine-independent combat rules, waves, score, ward, and terminal states |
| `Assets/Scripts/PinchGate.cs` | Fresh pinch detection and tracking recovery |
| `Assets/Scripts/PicoHands.cs` | Actual PICO SDK hand input, tracked view, and desktop fallback |
| `Assets/Scripts/ArenaVisuals.cs` | Procedural grove, materials, geometry, and world-space text |
| `Assets/Scripts/RunicSoundscape.cs` | Synthesized clips and positional sound playback |
| `Assets/Scripts/EmberveilGame.cs` | Scene bootstrap, enemies, attack telegraphs, projectiles, boss behavior, UI, and replay |
| `Assets/Editor/BuildEmberveil.cs` | Repeatable Android APK build entry point |
| `Tests/RulesCheck.cs` | Executable engine-independent rule checks |

## Portal description

> Emberveil: Last Light is a Unity fantasy arena-defense prototype for PICO OS 6.
> PICO SDK hand aim and pinch input cast runic bolts and raise a protective ward.
> Three escalating waves lead to a boss, with health, ward energy, combo scoring,
> victory/defeat, and replay. A procedural grove, glowing effects, world-space UI,
> and synthesized positional sound support the scene. Source implementation;
> Unity import, APK, and emulator validation are pending.

## Competition and remaining submission work

Planned track: **B · Unity** in the [PICO Space Program](https://pico-space-program.devpost.com/).
The use of Codex is documented as AI-assisted development. A working PICO build,
emulator capture, performance/comfort playtests, final build instructions and a
public demo under three minutes remain necessary before a final Devpost entry.
Frontier-model inference is not part of this game.

Original code and shaders are [MIT licensed](LICENSE). See
[third-party notices](THIRD_PARTY_NOTICES.md) for dependency licenses.
