# CaptureMado

<img src="Source/CaptureMado/Goma.png" width="96" alt="goma君">

Windows x64 向けの映像・音声モニターです。USB 接続の HDMI キャプチャーの映像と音声を確認し、許可したときだけ Codex などの MCP クライアントから取得できます。

ソースから使う場合は、先に[ビルド](#ビルド)を実行してください。以下の「App」はビルド時には「build/App」を指します。

## モニターの使い方

1. Phase 1 や CaptureView を閉じてから App フォルダーの CaptureMado.exe を起動します。実行ファイルだけを移動せずフォルダー全体を維持してください。
2. USB Video と USB Digital Audio を選択し「再生」。この機器の推奨設定は 1280×720 / 60 fps、MS2109 補正オンです。通常の再生だけなら AI 許可は不要です。
3. AI を使う場合だけ、再生中に右下の歯車 →「AI アクセス」を許可に切り替え、映像部分をクリックしてメニューを閉じます。許可は即時反映です。映像・画質・音声の変更も選択時点で反映され、再接続時にAIアクセスは禁止に戻ります。
4. 緑の「AI 許可中」は取得可能な状態です。取得中は赤橙色で種類を示し、終了表示を約3秒残します。操作バーを隠しても表示されます。左上のバッジ全体をクリックすると即座に禁止に戻ります。全画面でも使えます。
5. アプリ終了・入力の再接続・切断で許可はリセットされます。すでにクライアントへ送信されたデータは取り戻せません。

「詳細設定」にMS2109のステレオ補正、機器の再検出、切断があります。メニューは歯車、映像部分のクリック、Escで閉じられます。サブメニューでは左矢印かEscで戻ります。現在の同時再生は1入力です。複数台の同名映像デバイスには一覧で番号を付けますが、番号は接続順で変わる可能性があります。

画面クリックで停止と再開、Mでミュート、Fで全画面、Escで設定や全画面を解除します。スピーカーアイコンへのホバーで音量バーを表示します。ミュートや音量は手元のスピーカー専用です。AIへの音声取得禁止にはマスタースイッチを使ってください。HOLD中は表示された静止画を取得でき、音声の新規取得は拒否します。

## Codex

Codex CLI で初めて登録する場合は、App フォルダーの親ディレクトリ（ビルド時は build）から PowerShell で実行します。既存の会話でツールが表示されない場合は新しい会話で確認してください。


    codex mcp add capturemado -- (Resolve-Path .\App\Mcp\CaptureMado.Mcp.exe).Path
    codex mcp get capturemado

登録解除には `codex mcp remove capturemado` を使用します。McpフォルダーのexeはCodexが起動します。手動起動は不要です。

依頼例「capturemado の capture_frame で今のステージ名と SHARDS の数を確認し、capture_audio で3秒間の左右の音量を比べて。」

| ツール | 応答 |
|---|---|
| get_status | 許可中の状態、映像モード、表示fps、音声形式、最終取得時刻 |
| capture_frame | 映像のみのPNG 1枚と取得時刻・フレーム番号。HOLD時の時刻は読み出し時刻 |
| capture_audio | seconds は1〜5の整数、既定2。要求後の入力を16bit PCM WAVと左右のRMS・ピークdBFSで返す |
| get_audio_level | 1秒間の音声レベルのみ。無音のdBFSはnull |

## データ経路と範囲

アプリはWindowsの同一ユーザーに限定した名前付きパイプを使用し、MCPサーバーとは要求ごとにローカルで通信します。許可はクライアント単位ではなく同一ユーザーの接続全体に適用されます。このスイッチはCaptureMadoの連携だけを制御します。デスクトップのスクリーンショット等、他の経路は制御しません。
通常のモニター動作とMCP通信で画像・音声をファイルへ常時保存しません。Codex等に渡したデータは利用するクライアントの設定に従って処理・保存される可能性があります。常時監視、遡り録音、AIによる許可変更、再生操作はありません。映像と音声の取得は別々の要求です。


## 構成と検証

App/CaptureMado.exe がモニター、App/Mcp/CaptureMado.Mcp.exe がCodex用サーバーです。Brand/CaptureMado.ico に16〜256pxの20サイズを収録しています。16〜24pxと28〜48pxにはそれぞれVisor-Tiny.svgとVisor-Small.svgを使用し、大きいサイズはGoma-Visor.pngから作成しました。Brand/Visor-Preview.pngで明暗両方の背景での表示を確認できます。
動作確認では、再生中に AI アクセスが禁止の状態で、4つのツールがすべて要求を拒否することを確認してください。

## ビルド

Windows x64、.NET 10 SDK、NuGet接続を使用。CaptureMado フォルダーから実行します。

    dotnet publish Source/CaptureMado -c Release -o build/App
    dotnet publish Source/Bridge -c Release -o build/App/Mcp

## ライセンス

Copyright 2026 adachi6k

CaptureMado 本体と MCP サーバーのソースコード、およびドキュメント本文には [Apache License 2.0](LICENSE) を適用します。

以下の画像・アイコンはこのライセンスの対象外です。名称と画像の利用については [CaptureMado と goma君の利用ガイド](BRAND.md) を参照してください。

- `Brand/` 内の画像とアイコン
- `Source/CaptureMado/App.ico`
- `Source/CaptureMado/Goma.png`

第三者のライブラリやランタイムには、それぞれのライセンスが適用されます。[第三者コンポーネント一覧と配布前の確認事項](THIRD-PARTY-NOTICES.md) を参照してください。

上記の発行コマンドで、本体と MCP のそれぞれに `LICENSE`、`NOTICE`、`BRAND.md`、`THIRD-PARTY-NOTICES.md` と `licenses/` が入ります。依存パッケージの更新時は、空の出力先で再発行して通知を確認してください。
