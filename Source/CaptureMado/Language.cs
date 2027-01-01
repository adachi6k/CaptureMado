using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace CaptureMado;

public sealed partial class MainWindow
{
    void LanguageClick(object sender, RoutedEventArgs e)
    {
        var menu = new MenuFlyout();
        foreach (var (code, label) in Languages())
        {
            var option = new ToggleMenuFlyoutItem { Text = label, IsChecked = Ui.Preference == code };
            option.Click += (_, _) => ChangeLanguage(code);
            menu.Items.Add(option);
        }
        menu.ShowAt((FrameworkElement)sender);
    }

    static (string Code, string Label)[] Languages() =>
        [("auto", Ui.SystemDefault), ("ja", "日本語"), ("en", "English")];

    void LanguagePage()
    {
        MainList.Visibility = Off;
        SubList.Visibility = On;
        PageTitle.Text = Ui.Language;
        Choices.Children.Clear();
        Advanced.Visibility = Off;
        foreach (var (code, label) in Languages())
            Choices.Children.Add(Item(Ui.Preference == code ? "\uE73E" : "", label, null, () => ChangeLanguage(code)));
        MenuScroll.ChangeView(null, 0, null, true);
    }

    void ChangeLanguage(string code)
    {
        bool select = Message.Text == Ui.SelectSource;
        bool noDevice = Message.Text == Ui.NoCamera;
        bool denied = Message.Text == Ui.CameraDenied;
        bool saved = Ui.Set(code);
        ApplyLanguage();
        RefreshAudioWarning();
        if (select) Error(Ui.SelectSource);
        if (noDevice) Error(Ui.NoCamera);
        if (denied) Error(Ui.CameraDenied);
        if (Microphone.Items.Count > 0)
        {
            int index = Microphone.SelectedIndex;
            Microphone.Items[0] = Ui.NoAudio;
            Microphone.SelectedIndex = index;
        }
        if (reader != null)
        {
            Update();
            if (Access)
            {
                if (recording) Mark(Ui.Capturing + CaptureKind);
                else if (badgeUntil > Now) Mark(Ui.Captured + CaptureKind);
                else IdleBadge();
            }
            if (Panel.Visibility == On) Menu(true);
        }
        if (LegalLayer.Visibility == On)
        {
            DisplayLegal(about);
            if (!saved) { TermsError.Text = Ui.LanguageError; TermsError.Visibility = On; }
        }
        else if (!saved) Error(Ui.LanguageError);
    }

    void ApplyLanguage()
    {
        Root.Language = Ui.Japanese ? "ja-JP" : "en-US";
        foreach (var button in new[] { SetupLanguage, LegalLanguage })
        {
            button.Content = Ui.Japanese ? "日本語 ▾" : "English ▾";
            ToolTipService.SetToolTip(button, Ui.Language);
            AutomationProperties.SetName(button, Ui.Language);
        }
        ToolTipService.SetToolTip(PlayButton, Ui.PlayPause);
        ToolTipService.SetToolTip(MuteButton, Ui.Mute);
        AutomationProperties.SetName(Volume, Ui.Level);
        ToolTipService.SetToolTip(PeakGroup, Ui.Peak);
        ToolTipService.SetToolTip(SettingsButton, Ui.Settings);
        ToolTipService.SetToolTip(FullButton, Ui.FullScreen);
        AutomationProperties.SetName(SetupMascot, Ui.Mascot);
        SetupTitle.Text = Ui.SelectInput;
        ToolTipService.SetToolTip(SetupAbout, Ui.About);
        AutomationProperties.SetName(SetupAbout, Ui.About);
        VideoLabel.Text = Ui.Video;
        AutomationProperties.SetName(Camera, Ui.Video);
        FormatLabel.Text = Ui.Format;
        AutomationProperties.SetName(Format, Ui.Format);
        AudioLabel.Text = Ui.Audio;
        AutomationProperties.SetName(Microphone, Ui.Audio);
        AutomationProperties.SetName(RescanButton, Ui.ScanDevices);
        RescanText.Text = Ui.Rescan;
        AutomationProperties.SetName(StartButton, Ui.Play);
        PlayText.Text = Ui.Play;
        AiScope.Text = Ui.AiScope;
        AutomationProperties.SetHelpText(Master, Ui.AiScope);
        PrivacyLink.Content = Ui.OnlinePrivacy;
        AccessLabel.Text = Ui.AiAccess;
        AutomationProperties.SetName(Master, Ui.AiAccess);
        Master.OnContent = Ui.Allow;
        Master.OffContent = Ui.Deny;
        Stereo.Content = Ui.Stereo;
        ScanButton.Content = Ui.ScanDevices;
        DisconnectButton.Content = Ui.Disconnect;
        ReconnectText.Text = Ui.Reconnecting;
        CancelRetry.Content = Ui.CancelRetry;
        AutomationProperties.SetName(LegalMascot, Ui.Mascot);
        AcceptBox.Content = Ui.Agree;
        ExitButton.Content = Ui.Exit;
        ContinueButton.Content = Ui.Accept;
        AutomationProperties.SetName(DocChoice, Ui.Document);
        ArchiveLink.Content = Ui.Win2d;
        SdkLink.Content = Ui.Sdk;
        LibraryLink.Content = Ui.LibraryTerms;
        MicrosoftPrivacyLink.Content = Ui.MicrosoftPrivacy;
        ToolTipService.SetToolTip(AiBadge, Ui.Revoke);
    }
}
