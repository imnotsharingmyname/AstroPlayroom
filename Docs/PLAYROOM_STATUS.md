# ASTRO's PLAYROOM (2020, PPSA01325) — AstroPlayroom Fork Status

This repository is a dedicated fork of [AstroHybrid (`pcportastrobot`)](https://github.com/imnotsharingmyname/pcportastrobot) targeting **ASTRO's PLAYROOM (2020)** (`PPSA01325`, `IP9100-PPSA01325_00-PREINMASTER00000`, `01.905.000`, SDK `0x0100000000000000`) instead of Astro Bot (2024).

## Current Milestone: Boots & Renders In-Place from PS5 FPKG

### Verified Working
- **In-Place PS5 FPKG Streaming (No Full Extraction):**
  - Validated `PPSA01325` FPKG (`34,937` entries, outer PFS v2 + inner NAPS Kraken) using `ps5pkgx.exe` (`far-ps5pkg`).
  - Only startup files (`eboot.bin`, `sce_module/libc.prx`, `sce_module/libSceNpCppWebApi.prx`, `args.txt`, `pkg_metadata/param.json`, `pkg_metadata/trophy2/*`) are extracted; all game assets stream directly from the `.pkg` via `APS5_APP0_IMAGE`.
- **Native Windows PE Relinking (`AnyPS5`):**
  - `relinker.exe --windows --registry` converts `eboot.elf` (73 MB) + 2 guest modules (`libc.prx`, `libSceNpCppWebApi.prx`) into `AstroPlayroom.exe` (76.2 MB, 2,790 external PRX references, exit 0).
- **Kyty Hybrid GPU Bridge (`Source/kyty-hybrid/0103-feat-playroom-export-missing-libSceAgc-nids.patch`):**
  - First boot identified 4 `libSceAgc.prx` NIDs used by ASTRO's PLAYROOM that were already implemented in `KytyPS5/src/libs/libAgcDriver.cpp` but not yet forwarded in `kytyGpuNids.inc` / `kyty_gpu.def`:
    - `GIIW2J37e70` (`AgcDcbSetIndexSize`)
    - `IxYiarKlXxM` (`AgcDmaDataPatchSetDstAddressOrOffset`)
    - `cdDRpqcFGbU` (`AgcDmaDataPatchSetSrcAddressOrOffsetOrImmediate`)
    - `nApJjpKNBl4` (`AgcFuseShaderHalves`)
  - Exporting these 4 NIDs (`105` total graphics NIDs bound, `70` exports in `libSceAgc.prx` shim) resolved all 2,790 ELF imports.
- **Boot & Rendering (Tested on Windows x64, AMD Ryzen 5 5500 + NVIDIA RTX 5060, Vulkan 1.4):**
  - Boots cleanly without crashes, asserts, or unimplemented stubs.
  - Loads `title_new`, `intro`, and `opening` levels directly from the FPKG (`LoadLevelResources: title_new : 4.61s`, `intro : 0.03s`, `opening : 4.98s`).
  - Actively executes Vulkan draw/compute submissions (`DrawPrep 10s: 13,549 committed`, `DispatchOverlap 10s: 13,754 direct + 2,392 indirect dispatches`).
  - Mounts native savedata (`setupMemory2` / `getMemory2` / `setMemory2` -> `0x00000000`).
  - Loads all 51 ASTRO's PLAYROOM trophies (`trophy00.ucp`, 3 groups, `en-US`) and initializes the trophy notification relay.
  - Initializes controller input, rumble, lightbar, trigger effects, and motion sensor relay.
  - Initializes isolated Vulkan pipeline cache (`_PipelineCache\PPSA01325.bin`).

### Astro Bot-Specific Patches Disabled
To prevent corrupting ASTRO's PLAYROOM's executable or memory, the following Astro Bot (2024)-specific features/patches are disabled:
- `NonRT`, `SoftAssert`, `Ultrawide`, `SuperUltrawide`, `Patch0107`, `CommandBufferTable`, `HavokContactShapeGuard`, `GarlicPool`, `ClothPhysics`, and `Fixed1080pCap` binary patches in `GameSetup.cs` / `LauncherService.cs`.
- `ASTROHYBRID_GAME_SPEED` / `GameStepAddress` (disabled until a Playroom-specific step address is verified).
- Gameplay cheats (`CheatCatalog.cs` already gates on `PPSA21567 01.019`, so cheats remain safely off).
- Astro Bot `PPSA21567.kyplst` pipeline list (removed so Playroom builds its own `PPSA01325` cache).

### Next Steps Towards Full Playable Gameplay
1. Interactive desktop gameplay testing through the DualSense controller demo, CPU Plaza, and all 4 worlds (Cooling Springs, GPU Jungle, SSD Speedway, Memory Meadow).
2. Verify DualSense adaptive triggers, touchpad, microphone blow mechanic, and gyro/motion controls in Playroom's DualSense showcase.
3. Verify audio/music playback and trophy popups during live gameplay.
4. Record a Playroom-specific `PPSA01325.kyplst` pipeline list for pre-launch shader preparation.
5. Update Linux Avalonia launcher (`AstroHybrid.App.Avalonia`) and unit tests for `PPSA01325` parity.
