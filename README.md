# AstroPlayroom — ASTRO's PLAYROOM (2020) Native PC Port

<a href="https://recomplauncher.com"><picture><source media="(prefers-color-scheme: dark)" srcset="https://recomplauncher.com/assets/press/launcher/badge-light.svg"><img alt="Get it on RecompLauncher" src="https://recomplauncher.com/assets/press/launcher/badge-dark.svg" height="48"></picture></a>

**AstroPlayroom** is a dedicated standalone PC port & launcher for **ASTRO's PLAYROOM (2020, `PPSA01325`)**, forked from [AstroHybrid (`pcportastrobot`)](https://github.com/imnotsharingmyname/pcportastrobot). It reuses AstroHybrid's **AnyPS5** native x86-64 relinker and **KytyPS5** Vulkan hybrid graphics stack without modifying upstream AstroHybrid.

> **Legal Notice:** No game files, assets, encryption keys, or Sony proprietary files are included in this repository or its releases. You must supply your own legally obtained decrypted PS5 dump, `.zar` archive, or PS5 fake package (`.pkg`, `.ffpfsc`, `.ffpfs`, `.ffpkg`, `.exfat`) of **ASTRO's PLAYROOM (`PPSA01325`)**. Not affiliated with Sony Interactive Entertainment, Team ASOBI, NVIDIA, AMD, or Intel.

---

## Key Features

### Launcher & Installation
- **Polished Standalone Launcher (Windows WPF & Native Linux Avalonia):** Hardware detection, recommended settings, one-click setup, repair/rebuild, uninstall, crash log diagnostics, and an isolated updater pointing exclusively to `imnotsharingmyname/AstroPlayroom`.
- **In-Place PS5 FPKG & Archive Support:** Stream game data directly from `.pkg`, `.ffpfsc`, `.ffpfs`, `.ffpkg`, `.exfat`, `.zar`, or extracted dump folders without unpacking or duplicating the full ~11 GB image.
- **RecompLauncher Compatible:** Ships with an updated `recomplauncher.json` for `PPSA01325`.
- **Isolated Data:** Separate `PPSA01325` Vulkan pipeline cache (`_PipelineCache\PPSA01325.bin`), saves (`_sd_mem`), trophies (`_trophy`), settings, and logs.

### Graphics & Performance
- **Upscaling & Frame Generation:** NVIDIA DLSS Super Resolution / DLAA, DLSS Frame Generation (2x) / Multi Frame Generation (3x/4x) / Reflex, AMD FSR 3.1 / 4 upscaling & FSR Frame Generation, and optional Intel XeSS (when `libxess.dll` is present).
- **Display & Stability:** Resolution presets, fullscreen (`F11` / `Alt+Enter`), independent window sizing (`KYTY_GPU_WINDOW_WIDTH` / `KYTY_GPU_WINDOW_HEIGHT`), VSync, FPS limits, GPU adapter selection, persistent Vulkan pipeline caching, and `F2` performance overlay (native FPS, generated FPS, GPU stats).

### Controllers & DualSense Support
- **DualSense:** Haptics, adaptive triggers (`APS5_PAD_TRIGGER_STATE=1`), controller speaker (wired & wireless), microphone input (`libSceAudioIn` SDL capture), light bar, touchpad, and gyro/accelerometer motion (`ASTROHYBRID_PAD_MOTION=1`).
- **Other Controllers & Keyboard/Mouse:** DualShock 4, Xbox, Switch Pro, generic pads, and full Keyboard & Mouse controller mode with customizable key bindings and mouse sensitivity.

### Trophies & Mods
- **Local PlayStation Trophies:** Reads ASTRO's PLAYROOM's `trophy00.ucp` (51 trophies, 3 groups) with launcher trophy viewer and customizable in-game unlock notifications (`ABI 1.6`).
- **Mods Folder:** Drop loose replacement files into `mods/` without touching your source `.pkg` or dump.

---

## Astro Bot-Specific Features Intentionally Disabled
To avoid corrupting ASTRO's PLAYROOM's executable or memory, features that rely on Astro Bot (2024)-specific offsets or textures are disabled until independently verified for `PPSA01325`:
- Astro Bot binary patches (`NonRT`, `SoftAssert`, `Ultrawide`, `SuperUltrawide`, `Patch0107`, `CommandBufferTable`, `HavokContactShapeGuard`, `ClothPhysics`, `Fixed1080pCap`).
- `ASTROHYBRID_GAME_SPEED` / `GameStepAddress` memory probing.
- Gameplay cheats (`CheatCatalog` gates strictly on `PPSA21567 01.019`).
- Astro Bot's BC7 Xbox controller-prompt atlas (`controller-prompts.bin`) and `PPSA21567.kyplst` pipeline list.

---

## Current Verification Status

See [Docs/PLAYROOM_STATUS.md](Docs/PLAYROOM_STATUS.md) for detailed boot logs and engineering notes.

- **Verified:** FPKG in-place streaming (`PPSA01325` `01.905.000`, 34,937 entries), native Windows PE relinking (`AstroPlayroom.exe`, 2,790 PRX references), 4 newly exported `libSceAgc` NIDs (`Source/kyty-hybrid/0103-feat-playroom-export-missing-libSceAgc-nids.patch`), visible Windows desktop boot & Vulkan rendering (`title_new`, `intro`, `opening` levels loaded with 0 errors/stubs), savedata mount, 51 trophies loaded, Windows launcher build & managed dependency audit, and Linux CI build.
- **Pending interactive gameplay verification:** Full playthrough of the DualSense controller showcase (adaptive triggers, touchpad, microphone blow, gyro), CPU Plaza, all 4 worlds, live audio/music, and recording a Playroom-specific `PPSA01325.kyplst` pipeline list.

---

## Credits & Attribution
- **AstroHybrid (`pcportastrobot`):** [imnotsharingmyname](https://github.com/imnotsharingmyname/pcportastrobot) and all contributors (including PR authors for #420, #422, #423, #425, #436, #437, #453, #480, #251, #367).
- **AnyPS5:** [boykopovar/AnyPS5](https://github.com/boykopovar/AnyPS5)
- **KytyPS5:** [Jetsku/KytyPS5](https://github.com/Jetsku/KytyPS5)
- **PS5 Package Reader:** [danzig666/far-ps5pkg](https://github.com/danzig666/far-ps5pkg) (GPL-2.0)
