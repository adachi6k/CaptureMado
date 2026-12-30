# CaptureMado の第三者コンポーネント

CaptureMado 2.1 の Windows x64 自己完結型ビルド用。各コンポーネントの権利と利用条件はそれぞれの権利者に帰属します。本書は参照先の一覧です。各原文が優先されます。

## 本体・MCP 共通

- [.NET Runtime](https://github.com/dotnet/runtime)（Microsoft.NETCore.App.Runtime.win-x64）。発行時に選ばれたランタイムの MIT 本文と第三者通知を `licenses/dotnet/` に収録します。版は各実行ファイルに対応する `.deps.json` の runtimepack 項目に記録されます。
- MCP は標準入出力を使う独自実装です。下表の UI・音声用ライブラリは MCP 単体の配布物には含まれません。

## モニター本体

下記の保存先は発行フォルダーの `licenses/` からの相対パスです。NuGet パッケージの原文は発行時に復元済みパッケージからコピーします。

| コンポーネント | 条件・原文の場所 |
|---|---|
| NAudio.Core / NAudio.Wasapi 2.2.1 | Copyright 2020 Mark Heath。MIT。[v2.2.1 原文](https://github.com/naudio/NAudio/blob/v2.2.1/license.txt) と `NAudio-2.2.1.txt` |
| System.Numerics.Tensors 9.0.0 | MIT と第三者通知。 `Tensors/` |
| Microsoft.Web.WebView2 1.0.3179.45 | [SDK の利用条件](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.3179.45/License)と通知。 `WebView2/` |
| Microsoft.WindowsAppSDK 1.8.260921001 | [Microsoft の利用条件](https://www.nuget.org/packages/Microsoft.WindowsAppSDK/1.8.260921001/License)と通知。 `WindowsAppSDK/` |
| WindowsAppSDK.AI 1.8.79、Base 1.8.251216001、Foundation 1.8.260803002、InteractiveExperiences 1.8.260708001、Runtime 1.8.260921001、WinUI 1.8.260803003 | 本体と同一のライセンス原文は `WindowsAppSDK/` に集約。 |
| WindowsAppSDK.DWrite 1.8.25122902、Widgets 1.8.251231004 | 共通の利用条件。 `DWrite-Widgets/` |
| WindowsAppSDK.ML 1.8.2223 | 個別の利用条件と第三者通知。 `WindowsAppSDK-ML/` |
| Microsoft.Graphics.Win2D 1.3.2 | [公開ソースの MIT 本文](https://github.com/microsoft/Win2D/blob/winappsdk/main/LICENSE.txt)を `Win2D-source.txt` に収録。[NuGet 配布版](https://www.nuget.org/packages/Microsoft.Graphics.Win2D/1.3.2)の条件については下記参照。 |
| Microsoft.Windows.SDK.NET.Ref 10.0.26100.57（確認したビルド） | [Windows SDK の条件](https://aka.ms/WinSDKLicenseURL)。実際の版は発行結果で確認してください。 |

ビルドに Microsoft.Windows.SDK.BuildTools 10.0.26100.4654 と BuildTools.MSIX 1.7.20250829.1 を使用します。後者の SDK 利用条件と通知は `WindowsSDK-BuildTools-MSIX/` に参考収録します。ツール一式の再配布許可を示すものではありません。

## バイナリ公開前の確認

1. Windows App SDK 利用条件第3節の再配布要件を確認し、再配布者・エンドユーザーに必要な条件と同意手段を整えてください。通知の添付だけでこの確認は完了しません。
2. Win2D 1.3.2 のパッケージが指定する[ライセンス URL](https://www.microsoft.com/web/webpi/eula/eula_win2d_10012014.htm)では、確認時に当該条件を取得できませんでした。公開ソースの MIT 表示だけで DLL の再配布可否を判断せず、配布元に条件を確認してから公開してください。
3. 依存関係の更新時は、復元結果と発行フォルダーを照合し、本書と `Source/Directory.Build.targets` のパッケージ版・原文の所在を更新してください。空の出力先に発行し、本体と MCP の各フォルダーに通知を残してください。
