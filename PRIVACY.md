# CaptureMado privacy notice

This notice covers the CaptureMado Windows monitor and its local MCP bridge. Windows, device drivers, external websites and your AI client or provider have their own data practices.

## プライバシーポリシー（日本語）

CaptureMado（開発者 adachi6k）は、同梱コンポーネントへの同意後に映像・音声機器の名前、識別子、対応形式を調べます。形式確認のため再生前に USB Video を排他使用する場合があります。選択した映像と音声は表示・再生・音量測定のためメモリ上で処理します。通常は録画を保存せず、開発者への自動送信や利用状況の収集も行いません。MCP の設定は不要です。

AI アクセスは初期状態で禁止です。再生中に設定で許可すると、同じ Windows アカウントで動くアプリがローカルの名前付きパイプ経由で状態、静止画、1～5 秒の音声、1 秒間の音量を繰り返し取得できます。ミュートやスピーカー音量に関係なく入力音声が共有されます。一時停止中も静止画は取得できます。外部 AI への送信や履歴の保存はクライアントが行う場合があります。共有前に入力内容と送信先をご確認ください。

状態照会を除き、取得中は左上に種類を表示します。表示をクリックするか設定で禁止すると、処理中の取得もキャンセルします。送信済みのデータは取り消せません。切断・再接続・音声障害・終了で許可は失効します。必要に応じて再生復帰後に再許可してください。

同意記録、言語設定、例外ログ、任意の検証モードのログや画像の保存先は下表に記載しています。自動削除しないため、不要なファイルは終了後に削除してください。Windows の設定により、初回同意前にも .NET の障害情報が Microsoft に送信される場合があります。問い合わせは [SECURITY.md](SECURITY.md) の手順で @adachi6k へお願いします。公開の場に機器情報や映像・音声を投稿しないでください。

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

The AI badge indicates permission and shows frame, audio and level requests. A status query does not trigger the capture indicator. Click the badge or turn off the switch to cancel a pending capture and revoke permission. An audio failure, reconnect, disconnect or exit clears permission and the in-memory last capture time. Enable access manually after playback resumes if needed. Hold blocks new audio requests but leaves the held image available. Revocation cannot delete data already received by a client.

## Local files and retention

| Location | Contents and lifecycle |
| --- | --- |
| `%LOCALAPPDATA%\CaptureMado\terms.accepted` | A fingerprint of the component terms and agreement revision. Saved after acceptance. A missing or changed fingerprint triggers another prompt. |
| `%LOCALAPPDATA%\CaptureMado\language.txt` | Your explicit interface language choice, `ja` or `en`. Without a saved choice, the app uses the Windows UI language, defaulting to English for other languages. |
| `%TEMP%\CaptureMado-error.txt` | An unhandled application exception may write diagnostic text, including paths and system details. A later exception can overwrite it. |
| `verify.txt`, `compatibility.txt`, `fps.txt` | Optional hardware diagnostics (--verify, --check-audio, --check-compat, --fps-only). May include timestamps, device names, formats, audio levels, frame counts and error details. |
| `frame1.png`, `frame6.png` | The standard --verify test saves two input images. Use a non-sensitive source. |
| `ai-check.txt` | Optional --check-ai test stages, access checks and exception type on failure. No media. |

Diagnostic output goes beside the monitor executable in portable builds or under `%LOCALAPPDATA%\CaptureMado\Verification` in installed packages. Windows may redirect local files to per-package storage. Repeating tests can replace earlier files.

These files have no scheduled cleanup in CaptureMado. Exit the app before deleting them. Removing the portable application folder alone leaves files stored elsewhere. Deleting the language file restores automatic selection. Removing the consent record requires accepting again. The monitor does not send these files to the maintainer. Review and redact logs before sharing them.

Opening a web link in the license reader launches an external browser. Removing the MCP registration in Codex with `codex mcp remove capturemado` does not erase prior responses or modify other clients. Manage those copies with the relevant client or service.

For privacy or security concerns, follow the [private reporting instructions](SECURITY.md).
