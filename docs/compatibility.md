# Windows compatibility checks

The MSIX minimum is Windows.Desktop 10.0.26100.0 x64. This is a build target. Record actual runs separately for each combination. The GitHub Windows runner has development tools installed. Building and checking package contents there does not demonstrate clean-machine activation or USB capture.

## Test matrix

| Windows x64 | Package and device | Evidence | Status |
| --- | --- | --- | --- |
| Windows 11 Pro 26H2, 26300.10251, development tools installed | Extracted development MSIX, MS2109 534D:2109, USB Video and USB Digital Audio, Microsoft 10.0.26100.10248 | See results below | Partial |
| Development PC, earlier build | Installed development MSIX 1.9.3.0 to 1.9.4.0 | Local test signing, install, activation, update, MCP alias and removal in [#4](https://github.com/adachi6k/CaptureMado/issues/4) | Historical, not a retest of this build |
| Windows 11 24H2 build 26100, no development tools | Installed MSIX | Fresh install, first consent, launch, update and uninstall | Untested |
| Current Windows x64, no development tools | Installed MSIX | Same lifecycle and playback | Untested |
| Both clean systems | Second UVC chipset | Video, corresponding audio endpoint, source switching | Untested |
| All systems | Physical unplug/replug, system sleep/resume, physical no-device case, OS permission denial, other DPI settings | Manual steps below | Untested |

## MS2109 results on build 26300.10251

- Accepted the welcome screen manually in an extracted build. Playback and the layout checks ran three times, including a run with a competing capture process. These runs used the development package payload without Windows package registration.
- Selected 1280×720 → 1920×1080 → 1280×720 NV12 at a requested 60 fps. Each mode delivered moving video and advancing 48 kHz stereo sample counts, entered and left full screen, froze the presentation counter while input continued, then resumed. This checks operation, not sustained frame rate. The test kept speaker output muted. For audible output see [the separate MS2109 test](ms2109-audio.md).
- Disabled audio and reselected USB Digital Audio. A separate process requested exclusive video capture at startup. The first frame was delayed until the automatic reconnect about 6.3 seconds after selection. Relaunch after release passed. The warning text was not independently observed.
- At 150% scale and 360 × 260 effective pixels, both English and Japanese passed the setup and live menu checks. Verified header separation, menu bounds, scrolling to the end, format and language choices and enabled advanced controls programmatically. Manual keyboard navigation remains to be tested.
- Device absence and permission denial have bilingual message tests only. Windows privacy settings and power state were unchanged.

## Repeat the checks

1. On each test PC, use Windows PowerShell to run `./scripts/Get-CompatibilityInfo.ps1` from a trusted checkout. This script reads Windows, USB driver and package information without exporting device serial numbers. Record display scaling, package version, HDMI source and selected camera and audio names. Exclude private data when sharing results.
2. For clean-machine installation, sign a copy of the [development MSIX](../Packaging/Store/README.md) on the build machine. Use the same development identity and a higher version for the update. Transfer only signed packages and the public certificate to an isolated test PC. Use an account without prior consent data. Do not install an SDK or runtime to make the test pass. Record first-run consent, language, second launch, update, playback, MCP registration and removal. Remove any test trust after uninstall.
3. For a developer smoke test, run `CaptureMado.exe --check-compat` in a writable portable build. The current MSIX requires installation to resolve its Windows App Runtime dependency. This can take exclusive control of the default USB Video input and briefly enter full screen. Review the terms first. It starts muted, skips the MCP listener, tests English and Japanese without saving language changes, and writes compatibility.txt next to the monitor (Runtime for the portable ZIP). It does not save pictures or audio. Record SKIP, BLOCKED and FAIL separately. Direct execution after extraction does not test package identity or installation.
4. For each physical device, select it explicitly, then select its audio endpoint. Check offered 720p and 1080p formats, movement, gain, mute, hold and resume, and full-screen transitions. Switch between devices and back. Use the [audio checks](ms2109-audio.md) for actual speaker verification. The automatic check covers the default USB Video device and NV12 modes only.
5. With no camera connected, check the guidance. While another player owns the input, check the message, then release it and rescan. On a dedicated test PC, test camera and microphone denial separately and restore the original permissions. Do not change a shared PC's global privacy settings.
6. During playback, unplug and reconnect the same device. Test a real sleep and wake in both live and hold states. Record time to resume, selected source, audio, hold and AI permission. AI access must stay off until explicitly re-enabled. Synthetic power callbacks are not real sleep.
7. At 100%, 150% and 200% scaling, check the welcome screen, setup and settings in both languages. Resize to a small window and check scrolling, the last menu row, language, advanced settings and keyboard focus. Record the actual client size and scale. A smaller window at a single scale does not prove high-DPI support.
