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
