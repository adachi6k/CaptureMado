# CaptureMado 1.0.0 · Notes for certification

## Reviewer instructions

CaptureMado is a Windows x64 desktop monitor for a local video source. No app account, subscription, AI account or network service is required for monitoring. The hardware workflow needs a Windows-compatible capture device. No test credentials are needed.

### Without a capture device

1. Launch CaptureMado from Start on Windows 11 24H2 (build 26100) or later, x64. Use the language menu for English or Japanese. On first use, review the bundled terms and privacy information. Proceed only if you agree to the component terms. This does not authorize AI access.
2. Check the input selectors, language menu and About screen, including the version and notices. If no video device is detected, expect guidance to check the connection and rescan. Select Rescan. If a built-in camera is listed, the app may instead ask you to choose a source. No camera needs to be enabled for this check.
3. Playback, Hold and the AI access switch need an active video source. There is no built-in demo stream. See [English screen examples](https://github.com/adachi6k/CaptureMado/tree/main/Packaging/Store/Listing/en-US) or [Japanese examples](https://github.com/adachi6k/CaptureMado/tree/main/Packaging/Store/Listing/ja-JP). They use a sample illustration.

### With hardware

1. Connect a non-sensitive HDMI source to a USB capture adapter (tested example MS2109), then connect USB to the PC. Close other apps using the device. Allow Windows desktop camera access and, for audio, microphone access. CaptureMado may open USB Video exclusively to enumerate formats.
2. Choose USB Video, a supported mode such as 1280 × 720, and the matching USB Digital Audio input or No audio. Select Play. Check the live picture, then click the picture twice to hold and return to live video. Press F for full screen and Esc to exit. With audio, start at low output volume and press M to mute.
3. Open Settings using the gear. AI access starts off. Leave it off for normal use. Disconnect under Advanced and check that the setup screen returns.

### Optional local MCP check

The packaged console alias is capturemado-mcp.exe. The following PowerShell check starts the local bridge, reads its protocol version and exits without opening a device or sending media to any provider.

~~~powershell
'{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"review","version":"1"}}}' | & capturemado-mcp.exe
~~~

Expect serverInfo.name to be capturemado and serverInfo.version to be 1.0.0. For an optional end-to-end test, configure a trusted local stdio MCP client to launch that alias under the same Windows account. With playback active, get_status should return AI_ACCESS_DENIED. Manually enable AI access and retry get_status. Click the AI badge to revoke access and verify denial again. No media requests are needed.

A grant applies to eligible processes under the same account. They can request frames, short clips and levels repeatedly, even with speaker mute. An external client may retain or transmit data. The monitor cancels pending requests on revocation. Audio failure, reconnect and restart clear access.

### Restricted capability justification

runFullTrust is used for the packaged WinUI 3 desktop monitor and its companion console executable. The monitor uses MediaCapture and WASAPI for local input and playback. The console entry point supports stdio clients via an app execution alias and a user-restricted local named pipe. Both processes run with the signed-in user's privileges. They do not require administrator elevation, install a service or expose a network server. Windows privacy controls and the monitor's separate AI switch apply.

[Support](https://github.com/adachi6k/CaptureMado/blob/main/SUPPORT.md) · [Privacy](https://github.com/adachi6k/CaptureMado/blob/main/PRIVACY.md)
