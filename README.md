# CaptureMado

<img src="Source/CaptureMado/Goma.png" width="96" alt="Goma, the CaptureMado mascot">

CaptureMado is a Windows x64 video and audio monitor for USB capture devices. Watch an HDMI source in a window or full screen. An optional local MCP server lets an AI assistant inspect a frame or listen to a short sample **only while you allow access**.

## Interface language

The app follows the Windows UI language by default. Japanese Windows uses Japanese. Other languages fall back to English. Use the language menu on the welcome, input or About screen, or **Settings → Language (設定 → 言語)** during playback. Choose **日本語**, **English** or **Use Windows language (Windows に合わせる)**. The change takes effect immediately and is remembered for this Windows user.

Device names and operating system error details may use the language of Windows or the driver. License texts and project documents retain their original wording. Changing the interface language does not reset consent or grant AI access.

See the [privacy notice](PRIVACY.md) for local data and retention and the [security policy](SECURITY.md) for the trust model and private reporting instructions. Both documents are available under **About → Privacy and security**.

## Build from source

Use the .NET 10 SDK on Windows x64 with access to NuGet. Run these commands from the repository root in PowerShell.

```powershell
dotnet publish Source/CaptureMado -c Release -o build/App
dotnet publish Source/Bridge -c Release -o build/App/Mcp
.\build\App\CaptureMado.exe
```

Keep the entire `App` folder together. The monitor works without the MCP server. Before distributing any binaries, read the [redistribution checklist](THIRD-PARTY-NOTICES.md#before-distributing-binaries).

## First launch and About

Before the monitor scans devices or listens for MCP requests, review the bundled component terms. Select the checkbox and **Accept and start (同意して始める)** to continue, or **Exit (終了)** to quit without accepting. AI access remains off. The WinUI interface itself uses the Windows App SDK to display this screen.

The monitor saves a fingerprint of the agreement revision and bundled terms in `%LOCALAPPDATA%\CaptureMado\terms.accepted` for this Windows user. It asks again if the record is absent or the covered text changes. The app does not send the record anywhere. The standalone MCP bridge cannot enable the monitor.

Use the **ⓘ** button on the welcome or input screen, or **Settings → About (設定 → このアプリについて)** during playback, to view the version, component terms, Apache license, third-party notices, brand guidelines and privacy and security documents. Select a document from the drop-down. External references open in your browser. Press **Esc** to return.

## Monitor an input

1. Close other apps using the device. CaptureMado can open a device named `USB Video` in exclusive mode at startup to list its formats, even before playback.
2. Check **Video (映像)**, **Format (画質)** and **Audio (音声)**, then select **Play (再生)**. The app selects video and audio separately. If several devices share a name, check both selections each time you reconnect. Device numbering can change.
3. Move the pointer over the video for playback controls. Hover over the speaker to adjust volume. Click the video to hold or resume it. Press **M** to mute, **F** for full screen and **Esc** to close a menu or leave full screen.
4. Open the gear menu to change inputs. Changes apply immediately. Use **Advanced (詳細設定)** to rescan, disconnect or adjust stereo correction on supported MS2109 devices. Press the back arrow or **Esc** to leave a submenu.

The monitor plays one input at a time. For example, a tested MS2109 setup uses `USB Video`, 1280 × 720 at 60 fps and `USB Digital Audio`. Other devices may offer different formats.

## Connect Codex

With the Codex CLI installed, run these commands from the folder containing `App` (the `build` directory for the commands above).

```powershell
codex mcp add capturemado -- (Resolve-Path .\App\Mcp\CaptureMado.Mcp.exe).Path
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

## Artwork and licensing

Copyright 2026 adachi6k

The monitor and MCP source code and documentation text are licensed under the [Apache License 2.0](LICENSE). See [NOTICE](NOTICE) for attribution.

The artwork in `Brand/`, `Source/CaptureMado/App.ico` and `Source/CaptureMado/Goma.png` is excluded from that license. See the [brand guidelines](BRAND.md) for use of the name and mascot. The [icon preview](Brand/Visor-Preview.png) shows the 16–256 px icon collection at selected sizes on light and dark backgrounds.

Third-party components retain their own terms. Each publish directory includes `LICENSE`, `NOTICE`, `BRAND.md`, `THIRD-PARTY-NOTICES.md` and a `licenses/` folder. See [third-party notices](THIRD-PARTY-NOTICES.md) for details.
