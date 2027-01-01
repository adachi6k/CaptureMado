<img src="Source/CaptureMado/Goma.png" align="right" width="108" alt="Goma, the CaptureMado mascot">

# CaptureMado

**Debug real hardware with your AI coding assistant.**

Monitor HDMI video and audio on Windows while Codex or another compatible AI assistant checks the same output. CaptureMado’s local **Model Context Protocol (MCP)** server gives the assistant a way to request a frame, a short audio clip or channel levels as you work on the code.

**[Download CaptureMado v0.9.3 for Windows x64](https://github.com/adachi6k/CaptureMado/releases/download/v0.9.3/CaptureMado-v0.9.3-win-x64-portable.zip)** · Portable ZIP (100 MB) · English / 日本語

[Release notes](https://github.com/adachi6k/CaptureMado/releases/tag/v0.9.3) · [SHA-256 checksum](https://github.com/adachi6k/CaptureMado/releases/download/v0.9.3/SHA256SUMS.txt) · [Build from source](#build-from-source) · [サポート / Support](SUPPORT.md)

## Quick start

1. Verify the ZIP against the checksum above and extract the entire ZIP into an empty folder. No installer is needed. This build is unsigned, so Windows SmartScreen may show a warning.
2. Connect your HDMI capture device, review the [component terms](COMPONENT-TERMS.txt) and open **CaptureMado.exe**. Accept the terms to continue.
3. Select **Video**, **Format** and **Audio**, then click **Play**. Move the pointer over the video to show the controls.

**Optional AI access.** [Connect Codex](#connect-codex), then enable **AI access** in the gear menu during playback. Click the AI badge to stop sharing.

## How it works

![A capture card feeds HDMI video and audio to CaptureMado. The AI assistant requests a frame, audio clip or levels over MCP. You review its suggestion, update the board and test again.](docs/images/mcp-workflow.svg)

**You control sharing.** AI access starts off. While enabled, eligible clients under your Windows account can make repeated requests. The badge shows capture activity. Click it to revoke access. You can use CaptureMado on its own without configuring MCP.

## CaptureMado on Windows

| Select inputs | About and privacy |
| :---: | :---: |
| [![CaptureMado input screen with USB Video at 1280 × 720, 60 fps and USB Digital Audio selected](docs/images/input-en.jpg)](docs/images/input-en.jpg) | [![CaptureMado 0.9.0 About screen with component terms, licenses and privacy information](docs/images/about-en.jpg)](docs/images/about-en.jpg) |

*Captured on Windows with CaptureMado v0.9.0. Click either screenshot for the full-size view.*

## Debug a change together

Suppose the rightmost color bar disappears from an FPGA test pattern after a timing change. Connect the board’s HDMI output to a USB capture card, start playback and enable **AI access**. Ask your coding assistant:

> Use CaptureMado to grab a frame. Compare the visible bars with the test pattern defined in my HDL. Which part of the horizontal timing should we check first?

Review the suggestion, update the design and program the board. Then ask:

> Capture another frame and compare the right edge with the previous one. With the stereo test tone playing, measure both channels and tell me whether either one is silent.

The assistant gets the input frame without the player controls. Put the monitor on **Hold** to discuss a particular frame. For an audio issue, request the next 1–5 seconds as a WAV clip. Frame and audio requests are separate. CaptureMado does not continuously stream media to the assistant.

## Interface language

The app follows the Windows UI language by default. Japanese Windows uses Japanese. Other languages fall back to English. Use the language menu on the welcome, input or About screen, or **Settings → Language (設定 → 言語)** during playback. Choose **日本語**, **English** or **Use Windows language (Windows に合わせる)**. The change takes effect immediately and is remembered for this Windows user.

Device names and operating system error details may use the language of Windows or the driver. License texts and project documents retain their original wording. Changing the interface language does not reset consent or grant AI access.

See the [privacy notice](PRIVACY.md) for local data and retention and the [security policy](SECURITY.md) for the trust model and private reporting instructions. Both documents are available at first run and under **About → Privacy and security**. Read the [current privacy policy online](https://github.com/adachi6k/CaptureMado/blob/main/PRIVACY.md).

## Store compatibility and test builds

The development MSIX targets Windows 11 24H2 x64 (build 26100) or later. See the [compatibility matrix](docs/compatibility.md) for tested configurations and open checks. An extracted build was tested with MS2109 at 720p and 1080p and 150% scaling. Clean installations and other chipsets still need testing. Capture devices need a supported Windows video format. Select the corresponding audio input separately. If opening the camera fails, close competing capture apps, check Windows camera permissions for desktop apps and rescan.

For a CI build, open [Windows build and tests](https://github.com/adachi6k/CaptureMado/actions/workflows/windows.yml), select a successful run for the intended commit and download **CaptureMado-win-x64-test** from Artifacts. Extract it and verify each package against its adjacent SHA256SUMS.txt. Artifacts expire after 14 days. They are unsigned development builds. The ZIP can be extracted and run directly. Local MSIX testing requires [test signing and the Windows App Runtime framework](Packaging/Store/README.md#local-installation-test-only).

## Build from source

Use the .NET 10 SDK on Windows x64 with access to NuGet. Run these commands from the repository root in PowerShell.

```powershell
dotnet publish Source/CaptureMado -c Release -o build/App
dotnet publish Source/Bridge -c Release -o build/App/Mcp
.\build\App\CaptureMado.exe
```

Keep the entire `App` folder together. The monitor works without the MCP server. Before distributing any binaries, read the [redistribution checklist](THIRD-PARTY-NOTICES.md#before-distributing-binaries).

For an unsigned Windows x64 MSIX, see [Store builds and local testing](Packaging/Store/README.md).

### Build a portable ZIP locally

From the repository root on Windows x64, use PowerShell 7.2 or later with the .NET 10 SDK.

```powershell
pwsh -NoProfile -File .\scripts\New-Portable.ps1
```

Each run creates a new folder under `artifacts/portable/` containing a versioned ZIP and `SHA256SUMS.txt`. The script builds the launcher, monitor and MCP server, checks the folder layout, tests MCP initialization and verifies each archived file against the build output. It does not sign, upload or release anything.

Starting with v0.9.3, portable builds share one .NET runtime in `Runtime\`. Keep `Mcp\CaptureMado.Mcp.exe` next to that folder in its original layout. To reuse a registered absolute path, close the previous app and MCP client, move the old folder aside and extract the new ZIP at the same location. Extracting over an older version can leave obsolete DLLs behind. The updated .NET notice triggers a one-time review of the component terms.

The portable build uses the Windows .NET Framework 4.x compiler for the top-level `CaptureMado.exe` launcher. It starts the monitor in `Runtime\`, where the DLLs and component notices reside. The MCP path stays the same. When upgrading from v0.9.0, extract into an empty folder to avoid mixing old DLLs with the new launcher. If the folder path changes, update your MCP registration.

In that output folder, verify the ZIP before extracting it.

```powershell
$expected, $zip = (Get-Content -LiteralPath .\SHA256SUMS.txt -Raw).Trim() -split '  ', 2
if ((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne $expected) {
    throw 'ZIP checksum mismatch'
}
```

**SmartScreen:** The monitor and MCP server are unsigned. Windows may warn about an unrecognized app or unknown publisher after download. Verify the source and compare the checksum with a trusted copy before running the app. A matching checksum alone cannot prove publisher identity. Keep Windows protections enabled. See [Microsoft's SmartScreen guidance](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/smartscreen-reputation).

Extract the entire folder and follow [PORTABLE.md](PORTABLE.md) for startup and MCP setup. Portable builds still use local application data for settings and consent.

## First launch and About

Before the monitor scans devices or listens for MCP requests, review the bundled component terms. Select the checkbox and **Accept and start (同意して始める)** to continue, or **Exit (終了)** to quit without accepting. AI access remains off. The WinUI interface itself uses the Windows App SDK to display this screen.

Select **.NET Library License** on the welcome or About screen to see the [covered DLLs](licenses/dotnet/Library-Notice.txt) in both the monitor and the MCP server. The file list is available offline. Microsoft's full terms and privacy statement open in a browser. Review these terms before using the standalone MCP server, which has no consent screen.

The monitor saves a fingerprint of the agreement revision and bundled terms in `%LOCALAPPDATA%\CaptureMado\terms.accepted` for this Windows user. It asks again if the record is absent or the covered text changes, including the local .NET notice. Online documents are not fetched or tracked automatically. The app does not send the record anywhere. The standalone MCP bridge cannot enable the monitor.

Use the **ⓘ** button on the welcome or input screen, or **Settings → About (設定 → このアプリについて)** during playback, to view the version, component terms, Apache license, third-party notices, brand guidelines and privacy and security documents. Select a document from the drop-down. External references open in your browser. Press **Esc** to return.

## Monitor an input

1. Close other apps using the device. CaptureMado can open a device named `USB Video` in exclusive mode at startup to list its formats, even before playback.
2. Check **Video (映像)**, **Format (画質)** and **Audio (音声)**, then select **Play (再生)**. The app selects video and audio separately. If several devices share a name, check both selections each time you reconnect. Device numbering can change.
3. Move the pointer over the video for playback controls. Hover over the speaker to adjust volume. Click the video to hold or resume it. Press **M** to mute, **F** for full screen and **Esc** to close a menu or leave full screen.
4. Open the gear menu to change inputs. Changes apply immediately. Use **Advanced (詳細設定)** to rescan, disconnect or adjust stereo correction on supported MS2109 devices. Press the back arrow or **Esc** to leave a submenu.

The monitor plays one input at a time. For example, a tested MS2109 setup uses `USB Video`, 1280 × 720 at 60 fps and `USB Digital Audio`. Other devices may offer different formats.

### Measure frame delivery

The selected mode reports the requested format. Received counts frame-reader notifications per second. Display counts video frames submitted to the swap chain per second. Neither counter measures unique HDMI frames or physical screen refreshes. MCP get_status exposes the same two readings as callbackFps and fps when access is enabled.

For a repeatable check, run `CaptureMado.exe --fps-only` from a writable portable installation. It uses the default USB Video source at 1280 × 720 NV12, waits two seconds and logs five three-second intervals to `Runtime/fps.txt`, then closes. No pictures or audio files are written. Keep the source scene, USB connection, window size and other workloads fixed between runs. Close other players first.

If both readings are low, check the source and capture path before changing rendering settings. Compare the available 720p50 and 720p60 modes in the input menu. If only Display is low during live playback, check UI and GPU load. The monitor keeps the latest frame to avoid building a backlog.

### Automatic capture recovery

In v0.9.3 builds, Windows suspend releases the active streams. On resume, CaptureMado looks up the same camera group and format, then opens the selected audio endpoint again. The same video recovery runs if no video frames arrive for five seconds. While waiting, press **Esc** or **Stop reconnecting** to return to input selection. A held stream remains on hold with a fresh still frame. AI access is cleared on reconnect and must be explicitly enabled again.

If audio stops, the overlay identifies the affected input or output. CaptureMado keeps video open and retries audio after 1, 2, 4 and then 8 seconds between attempts. It uses the selected input device ID and the current Windows default playback device. Volume, mute and hold are preserved. Audio failure clears AI access.

If a device returns with a different ID, rescan and select it again. Unplugging a combined USB capture card can interrupt video as well.

### MS2109 audio diagnostics

See the [recovery procedure and hardware measurements](docs/ms2109-audio.md) for the tested conditions and limitations.

A stream of zero PCM samples still carries timing information. If the input meter stays at zero, check that the HDMI source is playing sound and sending stereo PCM. Check the selected USB Digital Audio endpoint. A muted player can still supply nonzero audio to an authorized MCP client because capture precedes speaker gain. Silence is reported as null dBFS. A missing stream produces an error instead.

Some MS2109 devices expose alternating samples as a 96 kHz mono stream. CaptureMado interprets these as 48 kHz stereo only for a matching input with stereo correction enabled. Check left and right separately with a known source before assuming the channel order. If the device already provides normal stereo, leave its format intact.

The monitor watches for nonempty input callbacks. If none arrive for five seconds, it reports an input failure and retries the selected endpoint. An explicit stop event can trigger recovery sooner. A driver can deliver multiple WASAPI packets per callback. The diagnostic counts callbacks, not USB transactions. Video should continue and AI access must be granted again after recovery.

- Run `dotnet run --project Tests/Audio -c Release` to check the timeout, silent PCM and a synthetic left-only then right-only stereo WAV without devices.
- Run `CaptureMado.exe --check-audio` from a writable portable installation with MS2109 selected by default. It starts muted, injects zero samples into the monitor, suppresses sample delivery to simulate a stall, stops the NAudio input and output in turn, and checks unavailable-input handling and cancellation. It replaces `Runtime/verify.txt` with device details, callback counts, frame counts, linear peak amplitudes, retry delays and recovery times. It does not save media or alter Windows audio settings.
- For a monitored run, add `--audio-live`. Wait for the input recovery checkpoint in the log, unmute at a comfortable level and confirm live playback. Manually grant AI access and check the authorized MCP audio tools. Close the settings panel, focus the player and press **O** once for the output stop. Confirm that AI access was cleared, then check playback and grant access again. Close the monitor after testing. This mode skips the missing-device test.

For a local hardware check, run `CaptureMado.exe --verify --verify-audio --720` from a writable build folder with a compatible USB capture device. This test stops each audio stream in turn, checks video progress and audio recovery, and writes results to `verify.txt` beside the monitor executable. It exits automatically.

For v0.9.3 recovery checks, use one of the following commands from the same folder. Each replaces `verify.txt` and records device names, formats, stream counters and power events. Neither captures images or audio files.

- `CaptureMado.exe --verify --verify-recovery --720` exercises the power callback without putting Windows to sleep, then tests a stopped video reader and cancellation.
- `CaptureMado.exe --verify --observe-resume --720` leaves the monitor running for a manual sleep and wake test. Check the log for the resume event, the first new frame and the sample count after recovery.

## Connect Codex

For the MSIX installation, use the [Windows execution alias](Packaging/Store/README.md#connect-codex-to-the-installed-monitor). The following instructions apply to portable and unpackaged builds.

With the Codex CLI installed, open PowerShell in the folder containing `CaptureMado.exe` (the extracted portable folder or `build\App` for a source build). Run these commands there.

```powershell
codex mcp add capturemado -- (Resolve-Path .\Mcp\CaptureMado.Mcp.exe).Path
codex mcp get capturemado
```

Codex starts the server. Open a new conversation if the tools are missing. To unregister it, run `codex mcp remove capturemado`.

### Control access

- **Off by default.** While playing, open the gear menu and enable **AI access (AI アクセス)**. The green badge indicates permission. An orange-red badge identifies a frame, audio or level request and shows completion for about three seconds.
- **Click the badge to revoke access**, including in full screen. Reconnecting, disconnecting or quitting also clears permission. A client may make repeated requests while access is on. Revoking access cannot recall data already sent.
- **Permission covers local clients running as the same Windows user.** It is shared across those clients, including clients other than Codex. The switch controls CaptureMado's named pipe only. It cannot prevent other applications from taking screenshots or recording independently.
- Volume and mute affect speaker output only. On hold, a client can still retrieve the displayed frame. New audio and level requests are unavailable.

| MCP tool | Result |
| --- | --- |
| `get_status` | Playback state, video mode, display frame rate, audio format and last capture time |
| `capture_frame` | One PNG without the overlay, frame number and read time. A held frame can be older than its read time. |
| `capture_audio` | The next 1–5 seconds of 16-bit PCM WAV audio, with per-channel RMS and peak levels in dBFS. Default duration is 2 seconds. |
| `get_audio_level` | One second of level measurements without the waveform. Silence returns null for dBFS. |

To check your setup, leave AI access off during playback and confirm all four tools deny requests. After enabling access, try asking Codex to “Use capturemado to describe the current frame and compare the left and right levels over three seconds.”

The monitor and bridge exchange data locally on demand. They do not continuously save video or audio. Frame and audio requests are separate. The client cannot enable access, control playback or retrieve past audio. Your AI client may transmit or retain the data it receives under its own settings and policies.

## Live HDMI and MCP capture

**Live HDMI monitoring.** Moving the pointer over the video reveals the input format and playback controls. Here, CaptureMado is displaying a 720p60 HDMI feed with 48 kHz stereo audio. AI access is off.

![CaptureMado showing a moonlit game scene with the live input format above and playback controls below](docs/images/hdmi-live.jpg)

**During an MCP request.** Codex requested five seconds of audio with `capture_audio`. The orange-red **AI capturing · Audio** badge stays visible after the controls fade. The title bar also shows the request. Click the badge to revoke access.

![CaptureMado showing the orange-red AI capturing · Audio badge over the HDMI feed while Codex receives audio](docs/images/mcp-active.jpg)

## Artwork and licensing

Copyright 2026 adachi6k

The monitor and MCP source code and documentation text are licensed under the [Apache License 2.0](LICENSE). See [NOTICE](NOTICE) for attribution.

The artwork in `Brand/`, `Source/CaptureMado/App.ico` and `Source/CaptureMado/Goma.png` is excluded from that license. See the [brand guidelines](BRAND.md) for use of the name and mascot. The [icon preview](Brand/Visor-Preview.png) shows the 16–256 px icon collection at selected sizes on light and dark backgrounds.

Screenshots may be used to illustrate CaptureMado. The captured content remains the property of its respective rights holders.

Third-party components retain their own terms. Each publish directory includes `LICENSE`, `NOTICE`, `BRAND.md`, `THIRD-PARTY-NOTICES.md` and a `licenses/` folder. See [third-party notices](THIRD-PARTY-NOTICES.md) for details.
