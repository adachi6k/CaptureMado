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
    static readonly string[] msTerms = ConsentRecord.Documents;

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
            TermsError.Text = fingerprint == "" ? Ui.TermsMissing :
                Ui.RecordError;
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
        LegalVersion.Text = info ? $"Version {version.ToString(3)}   ·   Windows x64" : Ui.Before;
        LegalSummary.Text = info
            ? Ui.Summary
            : Ui.Review;
        LegalIcon.Glyph = info ? "\uE711" : "\uE946";
        string nav = info ? Ui.Close : Ui.About;
        ToolTipService.SetToolTip(LegalNav, nav);
        AutomationProperties.SetName(LegalNav, nav);
        ConsentActions.Visibility = info ? Off : On;
        AboutFooter.Visibility = info ? On : Off;
        LegalRows.Children.Clear();
        LegalRows.Children.Add(Item("\uE8D7", Ui.Terms, "Microsoft", () =>
            ShowDocuments(Ui.Terms, msTerms)));
        LegalRows.Children.Add(Item("\uE756", ".NET Library License", Ui.LibraryScope, () =>
            ShowDocuments(".NET Library License", new[] { ConsentRecord.LibraryNotice })));
        LegalRows.Children.Add(Item("\uE943", Ui.Software, "Apache 2.0", () =>
            ShowDocuments(Ui.Software, new[] { "LICENSE", "NOTICE" })));
        LegalRows.Children.Add(Item("\uE8FD", Ui.Notices, "", ShowNotices));
        if (info) LegalRows.Children.Add(Item("\uE91B", Ui.Brand, "", () =>
            ShowDocuments(Ui.BrandGuide, new[] { "BRAND.md" })));
        LegalRows.Children.Add(Item("\uE72E", Ui.Privacy, "", () =>
            ShowDocuments(Ui.Privacy, new[] { "PRIVACY.md", "SECURITY.md" })));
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
                TermsError.Text = Ui.Changed;
                TermsError.Visibility = On;
                return;
            }
            consent.Save(fingerprint);
        }
        catch
        {
            TermsError.Text = Ui.SaveError;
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
        ShowDocuments(Ui.Notices, files.ToArray());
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
        PrivacyLink.Visibility = file == "PRIVACY.md" ? On : Off;
        LibraryLink.Visibility = MicrosoftPrivacyLink.Visibility = file == ConsentRecord.LibraryNotice ? On : Off;
        try { DocBody.Text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file)); }
        catch { DocBody.Text = Ui.ReadError; }
        DocScroll.ChangeView(null, 0, null, true);
    }
    void CloseDocument(object sender, RoutedEventArgs e)
    {
        ReaderLayer.Visibility = Off;
        LegalLayer.Visibility = On;
        LegalNav.Focus(FocusState.Programmatic);
    }
}
