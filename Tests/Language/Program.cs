using System;
using CaptureMado;

// Exercise selection without changing the current user's preference.
foreach (var (choice, windows, expected) in new[]
{
    ("auto", "ja-JP", true),
    ("auto", "ja", true),
    ("auto", "en-US", false),
    ("auto", "fr-FR", false),
    ("auto", "", false),
    ("ja", "en-US", true),
    ("en", "ja-JP", false),
    ("invalid", "ja-JP", true)
})
{
    if (Ui.IsJapanese(choice, windows) != expected)
        throw new Exception($"Language selection failed for {choice} on {windows}");
    Console.WriteLine($"PASS {choice} on {windows}");
}

foreach (var lang in new[] { "ja", "en" })
{
    Ui.UseForSession(lang);
    if (Ui.NoCamera == Ui.SelectSource || Ui.OpenError(new UnauthorizedAccessException()) != Ui.CameraDenied ||
        Ui.OpenError(new System.Runtime.InteropServices.COMException("denied", unchecked((int)0x80070005))) != Ui.CameraDenied ||
        !Ui.OpenError(new InvalidOperationException("busy")).StartsWith(Ui.CannotOpen) ||
        !Ui.NoCamera.Contains(lang == "ja" ? "再検出" : "rescan") ||
        !Ui.CameraDenied.Contains(lang == "ja" ? "プライバシー" : "privacy"))
        throw new Exception("Input guidance failed for " + lang);
    if (!Ui.AiScope.Contains(lang == "ja" ? "ミュート" : "muted") ||
        !Ui.AiScope.Contains(lang == "ja" ? "取り消せます" : "revoke") ||
        !Ui.OnlinePrivacy.Contains(lang == "ja" ? "ブラウザー" : "browser"))
        throw new Exception("AI sharing guidance failed for " + lang);
    Console.WriteLine("PASS input and AI sharing guidance " + lang);
}
