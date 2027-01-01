using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;

namespace CaptureMado;

public sealed partial class MainWindow
{
    // Opt-in test. Never enable the MCP listener or persist a language change.
    async Task CheckCompatibility()
    {
        async Task Wait(Func<bool> ready, string phase)
        {
            long deadline = Now + 15000;
            while (!ready())
            {
                if (closed || Now > deadline) throw new TimeoutException(phase);
                await Task.Delay(50);
            }
        }
        async Task LayoutCheck(bool live)
        {
            double scale = Root.XamlRoot.RasterizationScale;
            AppWindow.ResizeClient(new SizeInt32((int)Math.Ceiling(360 * scale), (int)Math.Ceiling(260 * scale)));
            await Task.Delay(300);
            foreach (string language in new[] { "en", "ja" })
            {
                Ui.UseForSession(language);
                ApplyLanguage();
                Menu(true);
                await Task.Delay(200);
                if (Panel.ActualWidth > Root.ActualWidth + 1 || Panel.ActualHeight > Root.ActualHeight + 1 ||
                    !MenuScroll.IsHitTestVisible || MenuScroll.ViewportHeight < 40)
                    throw new InvalidOperationException("Settings outside window");
                if (!live)
                {
                    if (!StartButton.IsEnabled || SetupActions.ActualWidth == 0 ||
                        SetupActions.TransformToVisual(Root).TransformPoint(default).Y <
                        SetupTitle.TransformToVisual(Root).TransformPoint(default).Y + SetupTitle.ActualHeight - 1)
                        throw new InvalidOperationException("Setup header overlap");
                }
                else
                {
                    if (Inputs.Children.Count != 3 || More.Children.Count != 3 || !Master.IsEnabled || Master.IsOn)
                        throw new InvalidOperationException("Missing settings");
                    Page(Ui.Format, Format);
                    await Task.Delay(150);
                    if (Choices.Children.Count == 0 || PageTitle.Text != Ui.Format)
                        throw new InvalidOperationException("Format menu");
                    LanguagePage();
                    if (Choices.Children.Count != 3 || PageTitle.Text != Ui.Language)
                        throw new InvalidOperationException("Language menu");
                    Page(Ui.Advanced, null);
                    if (Advanced.Visibility != On || !ScanButton.IsEnabled || !DisconnectButton.IsEnabled)
                        throw new InvalidOperationException("Advanced menu");
                    Menu(true);
                    await Task.Delay(200);
                }
                MenuScroll.ChangeView(null, MenuScroll.ScrollableHeight, null, true);
                await Task.Delay(150);
                if (MenuScroll.ScrollableHeight - MenuScroll.VerticalOffset > 2)
                    throw new InvalidOperationException("Cannot reach last row");
                Log($"PASS layout live={live} locale={Root.Language} size={Root.ActualWidth}x{Root.ActualHeight} scale={scale} scroll={MenuScroll.VerticalOffset}");
            }
        }
        try
        {
            string initial = Message.Text;
            var original = AppWindow.ClientSize;
            await LayoutCheck(false);
            AppWindow.ResizeClient(original);
            if (Camera.SelectedIndex < 0 || source == null || formats.Count == 0)
            {
                Log($"BLOCKED setup: {initial}");
                return;
            }
            Log($"device={Camera.SelectedItem}");
            int audio = Microphone.SelectedIndex;
            if (audio <= 0) Log("SKIP no default USB audio input");
            foreach (int height in new[] { 720, 1080, 720 })
            {
                int index = formats.FindIndex(f => f.VideoFormat.Height == height &&
                    f.VideoFormat.Width == (height == 720 ? 1280 : 1920) && f.Subtype == "NV12");
                if (index < 0) { Log($"SKIP {height}p NV12 unavailable"); continue; }
                Format.SelectedIndex = index;
                await Run();
                if (reader == null) throw new InvalidOperationException(Message.Text);
                await Wait(() => shown >= 10 && (audio <= 0 || sound?.Samples > 4800), "stream start");
                var video = reader;
                int frames = shown;
                long samples = sound?.Samples ?? 0;
                Full(null, null);
                await Wait(() => AppWindow.Presenter.Kind == AppWindowPresenterKind.FullScreen && shown > frames + 10, "enter full screen");
                Full(null, null);
                await Wait(() => AppWindow.Presenter.Kind != AppWindowPresenterKind.FullScreen, "leave full screen");
                Toggle(null, null);
                int held = shown, incoming = received;
                await Task.Delay(700);
                if (!paused || held != shown || received <= incoming) throw new InvalidOperationException("hold");
                Toggle(null, null);
                await Wait(() => shown > held + 10, "resume");
                if (reader != video || !muted || (audio > 0 && (sound == null || !sound.IsPlaying || sound.Samples <= samples)))
                    throw new InvalidOperationException("unexpected stream change");
                Log($"PASS {mode} full-screen/hold/resume shown={shown} audio={sound?.Description} samples={sound?.Samples}");
            }
            if (reader == null) throw new InvalidOperationException("No tested mode");
            if (audio > 0)
            {
                Microphone.SelectedIndex = 0;
                await Run();
                await Wait(() => shown > 5 && sound == null && audioLoop.IsCompleted, "disable audio");
                Microphone.SelectedIndex = audio;
                await Run();
                await Wait(() => shown > 5 && sound?.Samples > 4800, "restore audio");
                Log("PASS audio input off/on");
            }
            await LayoutCheck(true);
            Log("DONE compatibility");
        }
        catch (Exception e) { Log("FAIL " + e); }
        finally { if (!closed) Close(); }
    }
}
