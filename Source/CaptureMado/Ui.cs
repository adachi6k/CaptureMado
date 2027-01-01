using System;
using System.Globalization;
using System.IO;

namespace CaptureMado;

internal static class Ui
{
    internal static readonly string PreferencePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CaptureMado", "language.txt");

    internal static string Preference { get; private set; } = ReadPreference();
    internal static bool Japanese { get; private set; } = IsJapanese(Preference, CultureInfo.CurrentUICulture.Name);
    internal static bool IsJapanese(string preference, string language) =>
        preference == "ja" || (preference != "en" && language.Split('-')[0].Equals("ja", StringComparison.OrdinalIgnoreCase));

    static string ReadPreference()
    {
        try
        {
            var code = File.ReadAllText(PreferencePath).Trim();
            return code is "ja" or "en" ? code : "auto";
        }
        catch (IOException) { return "auto"; }
        catch (UnauthorizedAccessException) { return "auto"; }
    }

    internal static void UseForSession(string code)
    {
        Preference = code;
        Japanese = IsJapanese(code, CultureInfo.CurrentUICulture.Name);
    }

    internal static bool Set(string code)
    {
        UseForSession(code);
        try
        {
            if (code == "auto") File.Delete(PreferencePath);
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PreferencePath)!);
                File.WriteAllText(PreferencePath, code);
            }
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    internal static string Video => Japanese ? "映像" : "Video";
    internal static string Format => Japanese ? "画質" : "Format";
    internal static string Audio => Japanese ? "音声" : "Audio";
    internal static string Play => Japanese ? "再生" : "Play";
    internal static string Rescan => Japanese ? "再検出" : "Rescan";
    internal static string ScanDevices => Japanese ? "機器を再検出" : "Rescan devices";
    internal static string NoAudio => Japanese ? "音声なし" : "No audio";
    internal static string None => Japanese ? "なし" : "None";
    internal static string Automatic => Japanese ? "自動" : "Auto";
    internal static string Select => Japanese ? "選択" : "Select";
    internal static string SelectInput => Japanese ? "入力を選択" : "Select inputs";
    internal static string PlayPause => Japanese ? "再生 / 一時停止  (Space)" : "Play / pause  (Space)";
    internal static string Mute => Japanese ? "ミュート  (M)" : "Mute  (M)";
    internal static string Level => Japanese ? "音量" : "Volume";
    internal static string Peak => Japanese ? "入力ピーク L / R" : "Input peak L / R";
    internal static string Settings => Japanese ? "設定" : "Settings";
    internal static string FullScreen => Japanese ? "全画面  (F)" : "Full screen  (F)";
    internal static string Advanced => Japanese ? "詳細設定" : "Advanced";
    internal static string Stereo => Japanese ? "MS2109 ステレオ補正" : "MS2109 stereo correction";
    internal static string Disconnect => Japanese ? "切断" : "Disconnect";
    internal static string OnlinePrivacy => Japanese ? "最新のプライバシーポリシー（ブラウザーで開く）" : "Current privacy policy (opens in browser)";
    internal static string AiScope => Japanese
        ? "同じ Windows ユーザーのアプリが静止画・音声・音量を繰り返し取得し、外部に送信できます。ミュート中も共有されます。左上の AI 表示で取得中も取り消せます。"
        : "Apps running as you can repeatedly request frames, audio and levels, even when muted, and send them externally. Click the AI badge to revoke access, even during capture.";
    internal static string AiAccess => Japanese ? "AI アクセス" : "AI access";
    internal static string Allow => Japanese ? "許可" : "On";
    internal static string Deny => Japanese ? "禁止" : "Off";
    internal static string Revoke => Japanese ? "AI アクセスを直ちに禁止" : "Revoke AI access now";
    internal static string AiAllowed => Japanese ? "●  AI 許可中   ×" : "●  AI access on   ×";
    internal static string Capturing => Japanese ? "●  AI 取得中 · " : "●  AI capturing · ";
    internal static string Captured => Japanese ? "●  AI 取得終了 · " : "●  AI capture ended · ";
    internal static string Received => Japanese ? "   /   受信 " : "   /   Received ";
    internal static string Display => Japanese ? "   /   表示 " : "   /   Display ";
    internal static string NoCamera => Japanese ? "映像機器が見つかりません。USB 接続を確認して再検出してください。" : "No video device found. Check the USB connection and rescan.";
    internal static string CameraDenied => Japanese ? "カメラへのアクセスが拒否されました。Windows のプライバシー設定でデスクトップ アプリのカメラへのアクセスを確認してください。" : "Camera access denied. Check camera access for desktop apps in Windows privacy settings.";
    internal static string OpenError(Exception error) =>
        error is UnauthorizedAccessException || error.HResult == unchecked((int)0x80070005)
            ? CameraDenied : CannotOpen + error.Message;
    internal static string SelectSource => Japanese ? "映像入力を選択してください。機器が表示されない場合は再検出してください。" : "Select a video source. If it is missing, rescan devices.";
    internal static string NoModes => Japanese ? "対応する映像モードがありません。" : "No supported video formats were found.";
    internal static string NoVideo => Japanese ? "映像の開始に失敗しました " : "Could not start video. ";
    internal static string CannotOpen => Japanese ? "入力を開けません。ほかのアプリの使用状況と入力モードを確認してください。 " : "Cannot open the input. Close other apps using the device and check the format. ";
    internal static string DisplayFailed => Japanese ? "映像の表示に失敗しました。" : "Could not display video. ";
    internal static string Reconnecting => Japanese ? "キャプチャーデバイスに再接続しています…" : "Reconnecting to the capture device…";
    internal static string CancelRetry => Japanese ? "再接続を中止" : "Stop reconnecting";
    internal static string InputRetry => Japanese ? "音声入力が使えません。選択した機器に再接続しています…" : "Audio input unavailable. Reconnecting to the selected device…";
    internal static string OutputRetry => Japanese ? "音声出力が使えません。既定の再生機器に再接続しています…" : "Audio output unavailable. Reconnecting to the default playback device…";
    internal static string TermsMissing => Japanese ? "利用条件を読み込めません。配布フォルダーの内容を確認してください。" : "Could not read the terms. Check the application folder.";
    internal static string RecordError => Japanese ? "同意の記録を読み込めません。保存先を確認してください。" : "Could not read your acceptance record. Check the settings folder.";
    internal static string Before => Japanese ? "ご利用にあたって" : "Before you start";
    internal static string Summary => Japanese ? "実機の映像と音声を確認しながら、MCP 経由で AI と一緒にデバッグできます。" : "Debug hardware with your AI coding assistant. Share frames and short audio clips on demand over MCP.";
    internal static string Review => Japanese ? "同梱コンポーネントの利用条件をご確認ください。\nAI アクセスは初期設定でオフです。設定から別途許可できます。" : "Review the terms for the bundled components.\nAI access is off by default. You can enable it in Settings.";
    internal static string Close => Japanese ? "閉じる" : "Close";
    internal static string Terms => Japanese ? "同梱コンポーネントの利用条件" : "Bundled component terms";
    internal static string Software => Japanese ? "ソフトウェアライセンス" : "Software license";
    internal static string Notices => Japanese ? "第三者ライセンスと通知" : "Third-party licenses and notices";
    internal static string Brand => Japanese ? "goma君とブランドの利用ガイド" : "Goma and brand guidelines";
    internal static string BrandGuide => Japanese ? "ブランドの利用ガイド" : "Brand guidelines";
    internal static string Changed => Japanese ? "利用条件が変更されました。アプリを再起動してください。" : "The terms changed. Restart CaptureMado.";
    internal static string SaveError => Japanese ? "利用条件の確認または同意の保存ができません。ファイルと保存先を確認してください。" : "Could not verify the terms or save your choice. Check the files and folder permissions.";
    internal static string ReadError => Japanese ? "文書を読み込めません。配布フォルダーを確認してください。" : "Could not read the document. Check the application folder.";
    internal static string LibraryScope => Japanese ? "本体・MCP" : "Monitor & MCP";
    internal static string LibraryTerms => Japanese ? ".NET Library License 原文（ブラウザーで開く）" : ".NET Library License (opens in browser)";
    internal static string MicrosoftPrivacy => Japanese ? "Microsoft プライバシー声明（ブラウザーで開く）" : "Microsoft Privacy Statement (opens in browser)";
    internal static string Agree => Japanese ? ".NET を含む同梱コンポーネントの利用条件に同意します" : "I agree to the bundled component terms, including .NET.";
    internal static string Exit => Japanese ? "終了" : "Exit";
    internal static string Accept => Japanese ? "同意して始める" : "Accept and start";
    internal static string Document => Japanese ? "文書" : "Document";
    internal static string Win2d => Japanese ? "Microsoft Win2D 利用条件（保存版をブラウザーで開く）" : "Microsoft Win2D terms (archived, opens in browser)";
    internal static string Sdk => Japanese ? "Windows SDK 利用条件（Microsoft Learn）" : "Windows SDK terms (Microsoft Learn)";
    internal static string Mascot => Japanese ? "goma君" : "Goma";
    internal static string Language => Japanese ? "言語" : "Language";
    internal static string SystemDefault => Japanese ? "Windows に合わせる" : "Use Windows language";
    internal static string About => Japanese ? "このアプリについて" : "About";
    internal static string Privacy => Japanese ? "プライバシーとセキュリティ" : "Privacy and security";
    internal static string LanguageError => Japanese ? "言語を保存できません。今回のみ変更します。" : "Could not save the language. This change applies only to this session.";
}
