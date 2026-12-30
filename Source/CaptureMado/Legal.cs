using System;
using System.IO;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace CaptureMado;

public sealed partial class MainWindow
{
    bool started, about;
    string fingerprint = "";
    readonly ConsentRecord consent = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CaptureMado"));
    static readonly string[] msTerms = {
        "COMPONENT-TERMS.txt", "licenses/WindowsAppSDK/license.txt",
        "licenses/DWrite-Widgets/license.txt", "licenses/WindowsAppSDK-ML/license.txt",
        "licenses/WindowsSDK-BuildTools-MSIX/sdk_license.txt", "licenses/WebView2/LICENSE.txt"
    };

    async void CheckTerms(object sender, RoutedEventArgs args)
    {
        Root.Loaded -= CheckTerms;
        try
        {
            fingerprint = ConsentRecord.Fingerprint(AppContext.BaseDirectory, msTerms);
            if (consent.Matches(fingerprint)) { await StartMonitor(); return; }
        }
        catch (Exception) when (!started)
        {
            TermsError.Text = fingerprint == "" ? "利用条件を読み込めません。配布フォルダーの内容を確認してください。" :
                "同意の記録を読み込めません。保存先を確認してください。";
            TermsError.Visibility = On;
        }
        DisplayLegal(false);
    }

    void OpenAbout(object sender, RoutedEventArgs e) => ShowAbout();
    void ShowAbout() => DisplayLegal(true);
    void LegalNavigate(object sender, RoutedEventArgs e)
    {
        if (about) ReturnFromAbout(); else ShowAbout();
    }
    void ReturnFromAbout()
    {
        if (!started) { DisplayLegal(false); return; }
        RestoreMonitorControls();
    }

    void RestoreMonitorControls()
    {
        LegalLayer.Visibility = Off;
        MenuScroll.IsEnabled = true;
        Stage.IsHitTestVisible = true;
        Root.Focus(FocusState.Programmatic);
    }

    void DisplayLegal(bool info)
    {
        about = info;
        MenuScroll.IsEnabled = false;
        Stage.IsHitTestVisible = false;
        LegalLayer.Visibility = On;
        LegalKicker.Text = info ? "ABOUT" : "WELCOME";
        var version = typeof(MainWindow).Assembly.GetName().Version!;
        LegalVersion.Text = info ? $"Version {version.ToString(3)}   ·   Windows x64" : "ご利用にあたって";
        LegalSummary.Text = info
            ? "映像と音声をモニターし、必要なときだけ MCP 経由で AI に共有できます。"
            : "同梱コンポーネントの利用条件をご確認ください。\nAI アクセスは初期設定でオフです。設定から別途許可できます。";
        LegalIcon.Glyph = info ? "\uE711" : "\uE946";
        string nav = info ? "閉じる" : "About";
        ToolTipService.SetToolTip(LegalNav, nav);
        AutomationProperties.SetName(LegalNav, nav);
        ConsentActions.Visibility = info ? Off : On;
        AboutFooter.Visibility = info ? On : Off;
        LegalRows.Children.Clear();
        LegalRows.Children.Add(Item("\uE8D7", "同梱コンポーネントの利用条件", "Microsoft", () =>
            ShowDocuments("同梱コンポーネントの利用条件", msTerms)));
        LegalRows.Children.Add(Item("\uE943", "ソフトウェアライセンス", "Apache 2.0", () =>
            ShowDocuments("ソフトウェアライセンス", new[] { "LICENSE", "NOTICE" })));
        LegalRows.Children.Add(Item("\uE8FD", "第三者ライセンスと通知", "", ShowNotices));
        if (info) LegalRows.Children.Add(Item("\uE91B", "goma君とブランドの利用ガイド", "", () =>
            ShowDocuments("ブランドの利用ガイド", new[] { "BRAND.md" })));
        LegalScroll.ChangeView(null, 0, null, true);
        LegalNav.Focus(FocusState.Programmatic);
    }

    void AcceptanceChanged(object sender, RoutedEventArgs e) =>
        ContinueButton.IsEnabled = AcceptBox.IsChecked == true && fingerprint.Length > 0;
    void Decline(object sender, RoutedEventArgs e) => Close();
    async void AcceptTerms(object sender, RoutedEventArgs e)
    {
        if (started || about || AcceptBox.IsChecked != true || fingerprint == "") return;
        try
        {
            if (fingerprint != ConsentRecord.Fingerprint(AppContext.BaseDirectory, msTerms))
            {
                AcceptBox.IsChecked = false;
                TermsError.Text = "利用条件が変更されました。アプリを再起動してください。";
                TermsError.Visibility = On;
                return;
            }
            consent.Save(fingerprint);
        }
        catch
        {
            TermsError.Text = "利用条件の確認または同意の保存ができません。ファイルと保存先を確認してください。";
            TermsError.Visibility = On;
            return;
        }
        await StartMonitor();
    }

    void ShowNotices()
    {
        var files = new System.Collections.Generic.List<string> { "THIRD-PARTY-NOTICES.md" };
        try
        {
            files.AddRange(Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "licenses"),
                "*.txt", SearchOption.AllDirectories).OrderBy(p => p)
                .Select(p => Path.GetRelativePath(AppContext.BaseDirectory, p).Replace('\\', '/')));
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        ShowDocuments("第三者ライセンスと通知", files.ToArray());
    }
    void ShowDocuments(string title, string[] docs)
    {
        DocHeading.Text = title;
        DocChoice.ItemsSource = docs;
        DocChoice.SelectedIndex = 0;
        LegalLayer.Visibility = Off;
        ReaderLayer.Visibility = On;
        DocBack.Focus(FocusState.Programmatic);
    }
    void ReadDocument(object sender, SelectionChangedEventArgs e)
    {
        if (DocChoice.SelectedItem is not string file) return;
        ArchiveLink.Visibility = SdkLink.Visibility = file == msTerms[0] ? On : Off;
        try { DocBody.Text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file)); }
        catch { DocBody.Text = "文書を読み込めません。配布フォルダーを確認してください。"; }
        DocScroll.ChangeView(null, 0, null, true);
    }
    void CloseDocument(object sender, RoutedEventArgs e)
    {
        ReaderLayer.Visibility = Off;
        LegalLayer.Visibility = On;
        LegalNav.Focus(FocusState.Programmatic);
    }
}
