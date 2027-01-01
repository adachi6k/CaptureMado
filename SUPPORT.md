# CaptureMado サポート / Support

[English](#english) · [プライバシー / Privacy](PRIVACY.md) · [非公開の相談 / Private reports](SECURITY.md)

## 日本語

### HDMI 映像を表示するには？

映像機器の HDMI 出力を対応 USB キャプチャ機器の HDMI 入力につなぎ、USB 側を PC につなぎます。PC の HDMI 出力端子には入力できません。CaptureMado で映像、画質、音声を選んで再生します。音が不要な場合は音声なしを選べます。AI アクセスの許可や MCP の設定は不要です。

Store 版の対象は Windows 11 24H2（ビルド 26100）以降の x64 です。[動作確認状況](docs/compatibility.md)を参照してください。MS2109 で確認した形式でも、他の機器での対応や実際のフレームレートは異なります。

### 入力が見つからない、映像が黒い

- 同じ機器を使う他のアプリや別の CaptureMado を終了します。Windows の「設定 → プライバシーとセキュリティ → カメラ」でデスクトップアプリのアクセス設定を確認します。
- HDMI 出力元を確認し、USB を PC に直接接続して再検出します。映像機器が複数ある場合は選択先を確認し、一覧にあれば 720p を試します。再接続を中止するには Esc を押します。
- 画面左上が HOLD なら映像をクリックするか Space を押すと現在の映像に戻ります。ホールド中の映像を巻き戻す機能はありません。

### 音が聞こえない、左右がおかしい

歯車からキャプチャ機器に対応する音声入力を選びます。Windows のマイクのアクセス設定、既定の出力先、音量、ミュート、HDMI 出力元のステレオ PCM 設定を確認します。MS2109 で 96 kHz モノラルと認識される場合は「詳細設定」のステレオ補正を確認してください。通常のステレオ入力では補正は不要です。

### ポータブル版から移行するには？

1. ポータブル版を終了し、Store から CaptureMado をインストールします。初回画面で利用条件を確認し、入力と言語を確認して再生します。動作を確認するまで旧フォルダーを残しておけます。
2. モニターだけ使う場合は以上です。Codex に旧版を登録している場合のみ、[下記の手順](#codex)で登録を切り替えます。旧版のフォルダーを削除してもクライアント設定や取得済みの履歴は消えません。
3. AI アクセスは再生中に手動で許可します。同じ Windows ユーザーのアプリがミュート中の音声も取得し、外部に送信できます。左上の AI 表示をクリックすると取り消せます。再接続や音声障害、再起動後は再許可が必要です。

### 問い合わせ

[GitHub Issues](https://github.com/adachi6k/CaptureMado/issues) で既知の問題を検索できます。投稿には GitHub アカウントが必要です。配布形態、アプリと Windows のバージョン、機器の型番、選択形式、再現手順を記載してください。個人情報、シリアル番号、ログ、録画は公開しないでください。プライバシーやセキュリティの相談は [SECURITY.md](SECURITY.md) を参照してください。

## English

### How do I display HDMI video?

Connect the source’s HDMI output to the HDMI input of a compatible USB capture device. Connect that device to the PC over USB. A PC’s HDMI output cannot receive video. Choose video, format and audio in CaptureMado and select Play. You can choose no audio. Monitoring works without MCP or AI access.

The Store target is Windows 11 24H2 (build 26100) or later on x64. See the [compatibility matrix](docs/compatibility.md). Available modes and achieved frame rates vary by hardware and source.

### No input or a black picture?

- Close other apps using the device, including other copies of CaptureMado. Check desktop app access under Windows Settings → Privacy & security → Camera.
- Check the HDMI source, connect USB directly to the PC and rescan. Verify the selected device and try 720p if offered. Press Esc to stop reconnecting.
- If you see HOLD, click the video or press Space to return to live video. Hold freezes one frame without creating a playback history.

### No sound or incorrect stereo?

Select the matching audio input in Settings. Check Windows microphone access, default playback device, volume, mute and stereo PCM output at the source. For MS2109 devices reporting 96 kHz mono, check stereo correction under Advanced. Normal stereo inputs need no correction.

### Moving from the portable edition

1. Close the portable monitor. Install CaptureMado from the Store, review any terms shown and check language, inputs and playback. Keep the old folder until you have verified the new edition.
2. For monitoring alone you are done. If you registered the portable bridge in Codex, [switch the registration below](#codex). Deleting the old folder leaves client settings and previously received data intact.
3. Enable AI access manually during playback only if needed. Apps running as you can retrieve audio even when muted and forward it externally. Click the AI badge to revoke access. Reconnects, audio failures and restarts require a new grant.

### Contact

Search [GitHub Issues](https://github.com/adachi6k/CaptureMado/issues) or sign in to report the edition, app and Windows versions, device model, selected format and reproduction steps. Keep personal information, serial numbers, logs and recordings out of public reports. See [SECURITY.md](SECURITY.md) for private concerns.

## Codex

旧登録がポータブル版の capturemado であることを確認してから、PowerShell で切り替えます。エイリアスが見つからない場合は Windows の「アプリ実行エイリアス」を確認してください。切り替え後に Codex を再起動します。

Use PowerShell. Confirm the existing capturemado entry points to the portable edition before replacing it. If the alias is missing, check Windows App execution aliases. Restart Codex after switching.

~~~powershell
codex mcp get capturemado
$aliasPath = Join-Path $env:LOCALAPPDATA 'Microsoft\WindowsApps\capturemado-mcp.exe'
if (Test-Path -LiteralPath $aliasPath) {
    codex mcp remove capturemado
    if ($LASTEXITCODE -eq 0) { codex mcp add capturemado -- $aliasPath }
}
codex mcp get capturemado
~~~

[ポータブル版の登録に戻す / Restore portable registration](README.md#connect-codex)
