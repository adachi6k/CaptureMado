# CaptureMado privacy notice

This notice covers the CaptureMado Windows monitor and its local MCP bridge. Windows, device drivers, external websites and your AI client or provider have their own data practices.

## Windows runtime diagnostics

The .NET runtime starts before the monitor can show the consent screen. The MCP server also loads its own runtime. Depending on Windows settings, Windows Error Reporting may include additional .NET diagnostics in crash reports sent to Microsoft. See [Microsoft's Windows runtime notes](https://github.com/dotnet/core/blob/main/license-information-windows.md) and [Microsoft Privacy Statement](https://privacy.microsoft.com/privacystatement).

## Monitoring a source

After you accept the component terms, the monitor enumerates local video and audio devices. It uses device names, identifiers and supported formats to select inputs and detect compatible hardware. It can open a device named `USB Video` in exclusive mode before playback to enumerate formats. Check both selections, especially if several devices share a name.

During playback, the monitor processes frames and audio in memory to display video, play sound and show levels. Holding a frame keeps it available in memory. Normal monitoring and MCP requests do not continuously record to disk or create a media archive. CaptureMado does not implement an analytics service or automatically upload your media to an AI provider.

## Optional AI access

Accepting component terms does not grant AI access. You can monitor input without an MCP client. To share, enable **AI access** during playback. Permission applies to local clients under the same Windows account, not just the client you have open. Each request is separate and a client can repeat requests.

| Request | Data returned when allowed |
| --- | --- |
| `get_status` | Access and hold state, video mode, frame rate, audio format, mute state and last capture time |
| `capture_frame` | One PNG from the video input, frame number, read time, dimensions and hold state. The monitor overlay is excluded. |
| `capture_audio` | The next 1–5 seconds of input audio as a PCM WAV file, timing, format and per-channel levels, before speaker volume or mute |
| `get_audio_level` | One second of per-channel RMS and peak measurements plus timing and format. No audio waveform is returned. |

The monitor uses a local named pipe to communicate with the bridge. The bridge returns responses over standard output to the requesting client. A client may save, transmit or retain those responses, including in conversation history. Check its settings before sharing sensitive material or other people's voices. Share only what you are authorized to share.

The AI badge indicates permission and shows frame, audio and level requests. A status query does not trigger the capture indicator. Click the badge to revoke permission. Reconnecting, disconnecting and quitting also clear it. Hold blocks new audio requests but leaves the held image available. Revocation cannot delete data already received by a client.

## Local files and retention

| Location | Contents and lifecycle |
| --- | --- |
| `%LOCALAPPDATA%\CaptureMado\terms.accepted` | A fingerprint of the component terms and agreement revision. Saved after acceptance. A missing or changed fingerprint triggers another prompt. |
| `%LOCALAPPDATA%\CaptureMado\language.txt` | Your explicit interface language choice, `ja` or `en`. Without a saved choice, the app uses the Windows UI language, defaulting to English for other languages. |
| `%TEMP%\CaptureMado-error.txt` | An unhandled application exception may write diagnostic text, including paths and system details. A later exception can overwrite it. |
| `verify.txt` beside the monitor executable | Created or replaced in the optional `--verify` hardware test. May contain timestamps, device names, formats, audio levels, frame counters and error details. |

These files have no scheduled cleanup in CaptureMado. Exit the app before deleting them. Removing the portable application folder alone leaves files stored elsewhere. Deleting the language file restores automatic selection. Removing the consent record requires accepting again. The monitor does not send these files to the maintainer. Review and redact logs before sharing them.

Opening a web link in the license reader launches an external browser. Removing the MCP registration in Codex with `codex mcp remove capturemado` does not erase prior responses or modify other clients. Manage those copies with the relevant client or service.

For privacy or security concerns, follow the [private reporting instructions](SECURITY.md).
