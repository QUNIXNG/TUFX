# TUFX — Simplified Chinese UI

A Simplified Chinese interface for TUFX (TexturesUnlimited Special Effects): the settings window's post-processing effects and their parameters are translated. **Shaders and rendering code are untouched.**

```text
Upstream: KSPModStewards/TUFX 1.1.1.0
This fork: QUNIXNG/TUFX (UI localisation only)
Active:   automatically, when the game language is Simplified Chinese
```

TUFX is a post-processing *framework* for KSP rather than one fixed look: bloom, colour grading (LUT), depth of field, motion blur, ambient occlusion, anti-aliasing, lens distortion, vignette, film grain and more are each exposed as switches and sliders, saved per scene as cfg, so any look can be dialled in. Upstream ships presets such as `Default-KSC` and `Astronomer's Visual Pack`.

## What this fork adds

| Content | Path |
|---|---|
| Chinese strings | `GameData/TUFX/Localization/zh-cn.cfg` |
| English reference | `GameData/TUFX/Localization/en-us.cfg` |
| UI wiring | `Source/GUI/ConfigurationGUI.cs`, `Source/GUI/DebugGUI.cs` |

Translated: the window title, the "mode / parameter / current" labels, the save / reload / close buttons, both cameras' anti-aliasing, HDR, TAA, ambient occlusion, auto exposure, bloom, chromatic aberration, colour grading, depth of field, film grain, lens distortion, motion blur, scattering, vignette, plus the skybox and render-layer hints in the `TUFX-Debug` window.

**Deliberately left in English**: preset names such as `Default-KSC` and `Astronomer's Visual Pack` (they are real cfg keys); texture parameter IDs (`DirtTexture`, `SpectralLut`, `ExternalLut`, `LdrLut`, `Mask`); shader properties and enum values (`HDR`, `LUT`, `RGBA`, `MasterCurve`).

## Installation

Requirements: Windows / DirectX 11, a GPU with Shader Model 3.5 or newer, KSP 1.9.0+ (the `.version` file declares 1.12.3 minimum, 1.12 maximum), and **ModuleManager**.

Copy `TUFX/` into `GameData/`:

```
GameData/TUFX/TUFX.dll
GameData/TUFX/Localization/{en-us,zh-cn}.cfg
GameData/TUFX/Textures/...
```

Conflicts with **KS3P** — both own post-processing and cannot run together.

## Usage

1. In flight, press `Ctrl+T` (or click the toolbar icon) to open the settings window.
2. Pick an effect on the left, adjust its parameters on the right; checkboxes enable it.
3. "Save" writes the config for the current scene; "Reload" discards the edits.

Configs live in `GameData/TUFX/Configs/` by default. To keep several looks, copy a preset file and rename it — the **file name is the preset name**, which is why the Chinese UI still shows that file name.

## Building from source

.NET SDK plus `KSPBuildTools` (0.0.4) and `Krafs.Publicizer` (2.3.0); project at `Source/TUFX.csproj`, importing `TUFX.version.props`. Version and compatibility range live in `GameData/TUFX/TUFX.version`.

## Following upstream

```bash
git remote add upstream https://github.com/KSPModStewards/TUFX.git
git fetch upstream
git merge upstream/main
```

Conflicts usually appear in `Source/GUI/ConfigurationGUI.cs` and `Source/GUI/DebugGUI.cs`; a new upstream effect needs a matching entry in `zh-cn.cfg`.

## Known limitations

- UI only — logs, errors, and the URL inside `TUFX.version` stay English.
- A new upstream effect or parameter falls back to its English key name until translated.
- Preset *values* are untouched; only their names are translated.

## Version

`v1.1.1-zh.1` — based on upstream 1.1.1.0, adds the Simplified Chinese UI and rewrites this README. The assembly version is unchanged, so the game still reports the upstream version.

## License

Upstream declares `NOASSERTION` (no standard licence). Code and assets remain with KSPModStewards and its contributors; this fork adds a language file and UI wiring without changing upstream terms.

Upstream: https://github.com/KSPModStewards/TUFX
