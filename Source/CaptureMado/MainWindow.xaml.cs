using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Windowing;
using Microsoft.Graphics.Canvas;
using NAudio.CoreAudioApi;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using Windows.Graphics;
using Windows.Graphics.Imaging;
using Windows.Media.Capture;
using Windows.Media.Capture.Frames;
using Windows.Media.MediaProperties;
using Windows.System;
using Windows.Foundation;
using Windows.Storage.Streams;
using Windows.UI;
using Microsoft.UI;

namespace CaptureMado;

public sealed partial class MainWindow : Window
{
    const Visibility On = Visibility.Visible, Off = Visibility.Collapsed;
    readonly DispatcherTimer tick = new() { Interval = TimeSpan.FromMilliseconds(100) };
    readonly List<MediaFrameSourceGroup> cameras = new();
    readonly List<string> audioIds = new();
    readonly List<MediaFrameFormat> formats = new();
    MediaCapture? capture;
    MediaFrameSource? source;
    MediaFrameReader? reader;
    MonitorAudio? sound;
    IBuffer? bytes; CanvasDevice? gpu;
    CanvasSwapChain? chain;
    CanvasRenderTarget? still;
    bool paused, muted, inBar, busy, closed;
    int pending, shown, received, reported, reportedEvents;
    string callbackFps = "";
    long lastMove, lastRate, lastFrame;
    double ratio = 16d / 9;
    string fps = "", mode = "";
    static long Now => Environment.TickCount64;
    readonly bool compatibility = Environment.GetCommandLineArgs().Contains("--check-compat");
    readonly bool measureFps = Environment.GetCommandLineArgs().Contains("--fps-only");
    readonly bool audioCheck = Environment.GetCommandLineArgs().Contains("--check-audio");
    readonly bool verify = Environment.GetCommandLineArgs().Contains("--verify") || Environment.GetCommandLineArgs().Contains("--check-audio");
    // A packaged installation is read-only. Preserve the portable diagnostic layout.
    static string VerificationDirectory()
    {
        if (!MonitorEndpoint.Packaged)
            return AppContext.BaseDirectory;
        return Directory.CreateDirectory(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CaptureMado", "Verification")).FullName;
    }
    string report => Path.Combine(VerificationDirectory(), compatibility ? "compatibility.txt" : "verify.txt");
    void Log(string s) { if (verify || compatibility) File.AppendAllText(report, DateTime.Now.ToString("HH:mm:ss.fff") + " " + s + Environment.NewLine); }
    Microsoft.Graphics.Canvas.UI.Xaml.CanvasSwapChainPanel? Screen;
    public MainWindow()
    {
        InitializeComponent(); ApplyLanguage(); AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "App.ico"));

        var area = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
        int w = Math.Min(1280, Math.Min(area.Width * 9 / 10, (area.Height - 90) * 16 / 9));
        AppWindow.ResizeClient(new SizeInt32(w, w * 9 / 16));
        AppWindow.Move(new PointInt32(area.X + (area.Width - AppWindow.Size.Width) / 2, area.Y + (area.Height - AppWindow.Size.Height) / 2));
        Root.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler(Keys), true);
        Root.Loaded += CheckTerms;
        Closed += (_, _) =>
        {
            closed = true;
            if (powerHandle != 0) PowerUnregisterSuspendResumeNotification(powerHandle);
            appLife.Cancel(); tick.Stop(); Release(); gpu?.Dispose();
        };
    }
    async Task StartMonitor()
    {
        if (started || closed) return;
        Screen = new();
        SurfaceHost.Children.Add(Screen);
        started = true;
        RestoreMonitorControls();
        Stage.Visibility = On;
        Panel.Visibility = On;
        if (compatibility)
        {
            muted = true;
            File.WriteAllText(report, $"CaptureMado compatibility OS={Environment.OSVersion.Version} packaged={MonitorEndpoint.Packaged}\n");
        }
        else _ = Task.Run(Listen);
        if (verify && !measureFps) File.WriteAllText(report, "CaptureMado hardware test\n");
        Log($"client {AppWindow.ClientSize.Width}x{AppWindow.ClientSize.Height}");
        WatchPower();
        tick.Tick += Tick; tick.Start();
        await Scan();
        if (compatibility) await CheckCompatibility();
        else if (Environment.GetCommandLineArgs().Contains("--check-ai")) await VerifyAi();
        else if (audioCheck) { muted = true; await Run(); await VerifyAudio(); }
        else if (measureFps) await MeasureFps();
        else if (verify) await Test();
        else if (Environment.GetCommandLineArgs().Contains("--play") && Camera.SelectedIndex >= 0) await Run();
    }
    void Release()
    {
        PlaybackPulse.Stop();
        Revoke(); AiSettings.Visibility = Off;
        inBar = false; Volume.Visibility = Off; bytes = null;

        var old = reader; reader = null;
        if (old != null)
        {
            try { old.FrameArrived -= Arrived; } catch (Exception e) { Log(e.Message); }
            try { old.Dispose(); } catch (Exception e) { Log(e.Message); }
        }
        StopAudio();
        source = null;
        try { capture?.Dispose(); } catch (Exception e) { Log(e.Message); }
        capture = null;
        if (Screen != null) Screen.SwapChain = null;
        chain?.Dispose(); chain = null; still?.Dispose(); still = null;
        Hud.Visibility = Off; paused = false;
    }
    void Error(string s) { Message.Text = s; Message.Visibility = s == "" ? Off : On; if (s != "") Log(s); }
    void Lock(bool b) { busy = b; Panel.IsHitTestVisible = !b; StartButton.IsEnabled = !b; }
    static double Rate(MediaFrameFormat f) => (double)f.FrameRate.Numerator / Math.Max(1u, f.FrameRate.Denominator);
    static string Label(MediaFrameFormat f) => $"{f.VideoFormat.Width} × {f.VideoFormat.Height}    {Rate(f):0.##} fps    {f.Subtype}";
    async Task Scan()
    {
        if (busy) return; Lock(true);
        try
        {
            Error(""); Camera.Items.Clear(); cameras.Clear(); Format.Items.Clear(); formats.Clear();
            Microphone.Items.Clear(); audioIds.Clear(); Microphone.Items.Add(Ui.NoAudio); audioIds.Add("");
            using var devices = new MMDeviceEnumerator();
            foreach (var d in devices.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active))
            {
                using (d) { audioIds.Add(d.ID); Microphone.Items.Add(d.FriendlyName); }
            }
            Microphone.SelectedIndex = Math.Max(0, Microphone.Items.ToList().FindIndex(v => v.ToString()!.Contains("USB Digital Audio", StringComparison.OrdinalIgnoreCase)));
            foreach (var g in await MediaFrameSourceGroup.FindAllAsync())
            {
                if (!g.SourceInfos.Any(x => x.SourceKind == MediaFrameSourceKind.Color)) continue;
                cameras.Add(g); int ordinal = cameras.Count(x => x.DisplayName == g.DisplayName); Camera.Items.Add(ordinal == 1 ? g.DisplayName : $"{g.DisplayName} ({ordinal})");
            }
            int idx = cameras.FindIndex(g => g.DisplayName.Contains("USB Video", StringComparison.OrdinalIgnoreCase));
            if (idx >= 0) Camera.SelectedIndex = idx;
            else Error(cameras.Count == 0 ? Ui.NoCamera : Ui.SelectSource);
            if (idx >= 0 && reader == null) await OpenCamera(idx);
        }
        catch (Exception e) { Release(); Error(Ui.OpenError(e)); Log(e.ToString()); }
        finally { Lock(false); }
    }
    async Task OpenCamera(int idx)
    {
        capture?.Dispose(); capture = null; source = null;
        formats.Clear(); Format.Items.Clear();
        var cap = new MediaCapture(); capture = cap;
        await cap.InitializeAsync(new MediaCaptureInitializationSettings
        {
            SourceGroup = cameras[idx],
            StreamingCaptureMode = StreamingCaptureMode.Video,
            SharingMode = MediaCaptureSharingMode.ExclusiveControl,
            MemoryPreference = MediaCaptureMemoryPreference.Cpu
        });
        if (closed) return;
        source = cap.FrameSources.Values.Where(x => x.Info.SourceKind == MediaFrameSourceKind.Color)
         .OrderByDescending(x => x.Info.MediaStreamType == MediaStreamType.VideoRecord).First();
        foreach (var f in source.SupportedFormats.Where(f => !f.Subtype.Equals("MJPG", StringComparison.OrdinalIgnoreCase)).OrderByDescending(f => f.VideoFormat.Width).ThenByDescending(Rate).DistinctBy(Label))
        {
            formats.Add(f); Format.Items.Add(Label(f));
        }
        bool ms2109 = cap.MediaCaptureSettings.VideoDeviceId?.Contains("vid_534d&pid_2109", StringComparison.OrdinalIgnoreCase) == true ||
           cameras[idx].SourceInfos.Any(info => info.DeviceInformation?.Id?.Contains("vid_534d&pid_2109", StringComparison.OrdinalIgnoreCase) == true);
        Log("MS2109=" + ms2109);
        Stereo.Visibility = ms2109 ? On : Off;
        int best = ms2109 ? formats.FindIndex(f => f.VideoFormat.Width == 1280 && f.VideoFormat.Height == 720 && Rate(f) > 59) : -1;
        if (best < 0) best = formats.FindIndex(f => f.VideoFormat.Width == 1920 && f.VideoFormat.Height == 1080 && Rate(f) > 59);
        Format.SelectedIndex = best >= 0 ? best : 0;
        Log("modes " + string.Join(", ", formats.Take(10).Select(Label)));
    }
    async void SelectCamera(object sender, SelectionChangedEventArgs e)
    {
        if (busy || Camera.SelectedIndex < 0) return;
        Lock(true);
        try { Error(""); Release(); Menu(true); await OpenCamera(Camera.SelectedIndex); }
        catch (Exception ex) { Release(); Error(Ui.OpenError(ex)); }
        finally { Lock(false); }
    }
    async void Refresh(object sender, RoutedEventArgs e) { Release(); Menu(true); await Scan(); }
    async void Start(object sender, RoutedEventArgs e) => await Run();
    async Task Run(ResumeTarget? target = null)
    {
        if (busy || sleeping || closed || Camera.SelectedIndex < 0) return;
        int attempt = generation;
        bool Stale() => closed || generation != attempt || sleeping;
        Lock(true);
        try
        {
            Error(""); int idx = Format.SelectedIndex;
            if (reader != null) Release();
            if (target != null)
            {
                await RefreshGroup(target.GroupId);
                if (Stale()) return;
            }
            if (source == null) await OpenCamera(Camera.SelectedIndex);
            if (Stale()) return;
            if (formats.Count == 0) throw new Exception(Ui.NoModes);
            if (target != null)
            {
                idx = formats.FindIndex(f => Label(f) == target.FormatLabel);
                if (idx < 0) throw new InvalidOperationException("Waiting for the selected format");
                paused = target.Hold;
            }
            if (idx >= 0 && idx < formats.Count) Format.SelectedIndex = idx;
            var choice = formats[Format.SelectedIndex]; mode = Label(choice); Log("selected " + mode);
            await source!.SetFormatAsync(choice);
            if (Stale()) return;
            gpu ??= CanvasDevice.GetSharedDevice();
            ratio = (double)choice.VideoFormat.Width / choice.VideoFormat.Height;
            Fit();
            still = new CanvasRenderTarget(gpu, choice.VideoFormat.Width, choice.VideoFormat.Height, 96, Windows.Graphics.DirectX.DirectXPixelFormat.B8G8R8A8UIntNormalized, CanvasAlphaMode.Ignore);
            chain = new CanvasSwapChain(gpu, (float)Stage.Width, (float)Stage.Height, 96);
            Screen!.SwapChain = chain;
            var next = await capture!.CreateFrameReaderAsync(source, MediaEncodingSubtypes.Bgra8);
            if (Stale()) { next.Dispose(); return; }
            reader = next;
            reader.AcquisitionMode = MediaFrameReaderAcquisitionMode.Realtime;
            reader.FrameArrived += Arrived;
            shown = reported = received = reportedEvents = 0;
            callbackFps = fps = "";
            lastFrame = Now;
            lastRate = System.Diagnostics.Stopwatch.GetTimestamp();
            var status = await reader.StartAsync();
            if (Stale()) return;
            if (status != MediaFrameReaderStartStatus.Success) throw new Exception(Ui.NoVideo + status);
            // Release hides the row and revokes permission. Restore only the row.
            AiSettings.Visibility = On;
            StartAudio();
            fps = ""; Update(); Menu(false);
        }
        catch (Exception e)
        {
            Log(e.ToString());
            if (Stale()) return;
            if (target != null) RetryFailed();
            else { Release(); Menu(true); Error(Ui.OpenError(e)); }
        }
        finally
        {
            Lock(false);
            if (!closed && Stale()) { Release(); if (reconnect == null) Menu(true); }
        }
    }
    void Arrived(MediaFrameReader sender, MediaFrameArrivedEventArgs args)
    {
        if (sender != reader || closed) return;
        Interlocked.Increment(ref received);
        if (Interlocked.Exchange(ref pending, 1) != 0) return;
        if (!DispatcherQueue.TryEnqueue(() =>
        {
            Interlocked.Exchange(ref pending, 0);
            if (sender != reader || closed) return;
            try
            {
                using var f = sender.TryAcquireLatestFrame();
                var v = f?.VideoMediaFrame; if (v == null) return;
                lastFrame = Now;
                if (paused && shown > 0 && reconnect == null) return;

                using var cpu = v.SoftwareBitmap;

                if (cpu == null) return;
                using var conv = cpu.BitmapPixelFormat == BitmapPixelFormat.Bgra8 ? null : SoftwareBitmap.Convert(cpu, BitmapPixelFormat.Bgra8);
                var pixels = conv ?? cpu;
                uint size = (uint)(pixels.PixelWidth * pixels.PixelHeight * 4);
                if (bytes == null || bytes.Capacity != size) bytes = new Windows.Storage.Streams.Buffer(size);
                pixels.CopyToBuffer(bytes);
                still!.SetPixelBytes(bytes);
                if (shown == 0) Log("first frame " + still.Size + " CPU upload to D3D11");
                Present(); shown++;
                if (reconnect != null && !busy)
                {
                    reconnect = null;
                    Reconnecting.Visibility = Off;
                    Log("video reconnected");
                    if (verify) _ = ReportRecovery();
                }
            }
            catch (Exception e) { Log(e.ToString()); RequestReconnect(); }
        })) Interlocked.Exchange(ref pending, 0);
    }
    void Present()
    {
        if (chain == null || still == null) return;
        using (var ds = chain.CreateDrawingSession(Colors.Black))
        {
            ds.DrawImage(still, new Rect(0, 0, chain.Size.Width, chain.Size.Height));
        }
        chain.Present(0);
    }
    void Layout(object sender, SizeChangedEventArgs e) => Fit();
    void Fit()
    {
        if (Stage == null || Root.ActualWidth < 1) return;
        double w = Math.Min(Root.ActualWidth, Root.ActualHeight * ratio), h = w / ratio;
        Stage.Width = Math.Max(1, Math.Floor(w)); Stage.Height = Math.Max(1, Math.Floor(h));
        bool compact = Root.ActualWidth < 490;
        SetupMascot.Visibility = compact ? Off : On;
        SetupHeading.FontSize = compact ? 19 : 26;
        Grid.SetRow(SetupActions, compact ? 1 : 0);
        if (reader == null) Panel.Padding = new Thickness(compact ? 10 : 24);
        Panel.Width = Math.Max(100, Math.Min(reader == null ? 508 : 322, (reader == null ? Root.ActualWidth : w) - 26));
        bool overlay = reader != null && h > 184;
        Panel.HorizontalAlignment = overlay ? HorizontalAlignment.Right : HorizontalAlignment.Center;
        Panel.VerticalAlignment = overlay ? VerticalAlignment.Bottom : VerticalAlignment.Center;
        Panel.Margin = overlay ? new Thickness(0, 0, (Root.ActualWidth - w) / 2 + 14, (Root.ActualHeight - h) / 2 + 60) : new Thickness(0);
        Panel.MaxHeight = Math.Max(100, overlay ? h - 72 : Root.ActualHeight - 16);
        if (chain != null && w > 1 && h > 1 && (Math.Abs(chain.Size.Width - Stage.Width) > 0.9 || Math.Abs(chain.Size.Height - Stage.Height) > 0.9)) { chain.ResizeBuffers((float)Stage.Width, (float)Stage.Height); Present(); }
    }
    void Menu(bool open)
    {
        bool live = reader != null;
        Welcome.Visibility = live ? Off : On;
        Panel.BorderThickness = new Thickness(live ? 0 : 1);
        Panel.CornerRadius = new CornerRadius(live ? 13 : 18);
        Setup.Visibility = live ? Off : On;
        MainList.Visibility = live ? On : Off;
        SubList.Visibility = Off;
        Panel.Padding = live ? new Thickness(5, 6, 5, 6) : new Thickness(24);
        Panel.Visibility = open ? On : Off;
        if (live && open) BuildList();
        MenuScroll.ChangeView(null, 0, null, true);
        Fit(); Show();
        if (!open) Root.Focus(FocusState.Programmatic);
    }
    void Show() { lastMove = Now; if (reader != null) Hud.Visibility = On; }
    void Wake(object s, PointerRoutedEventArgs e) => Show();
    void EnterBar(object s, PointerRoutedEventArgs e) { inBar = true; Show(); }
    void ExitBar(object s, PointerRoutedEventArgs e) { inBar = false; Show(); }
    void ShowVolume(object s, PointerRoutedEventArgs e)
    {
        Volume.Width = Math.Clamp(Stage.Width - 244, 48, 112);
        Volume.Visibility = On;
    }
    void HideVolume(object s, PointerRoutedEventArgs e) { if (!e.GetCurrentPoint(Volume).Properties.IsLeftButtonPressed) Volume.Visibility = Off; }
    void Tick(object? sender, object e)
    {
        if (busy || sleeping || closed) return;
        if (reader == null)
        {
            if (reconnect != null && Now >= retryAt) _ = Run(reconnect);
            return;
        }
        if (Access && !recording && badgeUntil > 0 && Now >= badgeUntil) { badgeUntil = 0; IdleBadge(); }
        long timestamp = System.Diagnostics.Stopwatch.GetTimestamp();
        double seconds = System.Diagnostics.Stopwatch.GetElapsedTime(lastRate, timestamp).TotalSeconds;
        if (seconds >= 1)
        {
            int events = Volatile.Read(ref received);
            callbackFps = $"{(events - reportedEvents) / seconds:0.0}";
            fps = $"{(shown - reported) / seconds:0.0}";
            lastRate = timestamp;
            reportedEvents = events;
            reported = shown;
            Update();
        }
        if (!paused && !inBar && Panel.Visibility == Off && Now - lastMove > 2400) Hud.Visibility = Off;
        LeftMeter.Value = 100 * (sound?.Left ?? 0); RightMeter.Value = 100 * (sound?.Right ?? 0);
        if (Now - lastFrame > 5000) RequestReconnect();
    }
    float Gain => muted || paused ? 0 : (float)(Volume.Value / 100);
    void Update()
    {
        if (Speaker == null || Volume == null) return;
        if (sound != null) sound.Gain = Gain;
        Speaker.Glyph = muted || Volume.Value == 0 ? "\uE74F" : "\uE767";
        PlayIcon.Glyph = paused ? "\uE768" : "\uE769";
        State.Text = paused ? "Ⅱ HOLD" : "● LIVE";
        Info.Text = mode + "   /   " + (sound?.Description.Replace("  MS2109","") ?? Ui.NoAudio) + (paused || fps == "" ? "" : Ui.Received + callbackFps + Ui.Display + fps + " fps");
    }
    void GainChanged(object s, RangeBaseValueChangedEventArgs e) { muted = false; Update(); }
    void Mute(object? s, RoutedEventArgs? e) { muted = !muted; Update(); Show(); }
    void Toggle(object? s, RoutedEventArgs? e)
    {
        if (reader == null || busy) return;
        paused = !paused;
        if (paused) sound?.CancelRequest();
        Update();
        Show();

        // The pulse shows the action just taken. The toolbar offers the next action.
        PlaybackPulse.Stop();
        PauseFeedback.Visibility = paused ? On : Off;
        PlayFeedback.Visibility = paused ? Off : On;
        PlaybackPulse.Begin();
    }
    void TapVideo(object s, TappedRoutedEventArgs e) { if (reader != null) { if (Panel.Visibility == On) Menu(false); else Toggle(null, null); } }
    void Settings(object s, RoutedEventArgs e) { if (!busy) Menu(Panel.Visibility != On); }

    void Stop(object s, RoutedEventArgs e) { Release(); Menu(true); Error(""); }
    void Full(object? s, RoutedEventArgs? e)
    {
        bool full = AppWindow.Presenter.Kind != AppWindowPresenterKind.FullScreen;
        AppWindow.SetPresenter(full ? AppWindowPresenterKind.FullScreen : AppWindowPresenterKind.Default);
        FullIcon.Glyph = full ? "\uE73F" : "\uE740"; Show();
    }
    void Keys(object s, KeyRoutedEventArgs e)
    {
        if (e.Handled || e.KeyStatus.WasKeyDown) return;
        if (LegalLayer.Visibility == On || ReaderLayer.Visibility == On)
        {
            if (e.Key == VirtualKey.Escape)
            {
                if (ReaderLayer.Visibility == On) CloseDocument(s, e);
                else if (about) ReturnFromAbout();
                else Close();
                e.Handled = true;
            }
            return;
        }
        if (reconnect != null)
        {
            if (e.Key == VirtualKey.Escape) { CancelReconnect(s, e); e.Handled = true; }
            return;
        }
        if (!started || reader == null) return;
        if (e.Key == VirtualKey.Escape) { if (SubList.Visibility == On) Menu(true); else if (Panel.Visibility == On) Menu(false); else if (AppWindow.Presenter.Kind == AppWindowPresenterKind.FullScreen) Full(null, null); }
        else if (Panel.Visibility == On) return;
        else if (audioCheck && e.Key == VirtualKey.O) advanceAudioTest = true;
        else if (e.Key == VirtualKey.M) Mute(null, null);
        else if (e.Key == VirtualKey.F) Full(null, null);
        else if (e.Key == VirtualKey.Space) Toggle(null, null);
        else return; e.Handled = true;
    }
    async Task Test()
    {
        if (Camera.SelectedIndex < 0) { Close(); return; }
        if (Environment.GetCommandLineArgs().Contains("--1080")) Format.SelectedIndex = formats.FindIndex(f => f.VideoFormat.Width == 1920 && f.VideoFormat.Height == 1080 && Rate(f) > 59 && f.Subtype == "NV12");
        if (Environment.GetCommandLineArgs().Contains("--720")) Format.SelectedIndex = formats.FindIndex(f => f.VideoFormat.Width == 1280 && f.VideoFormat.Height == 720 && Rate(f) > 59);
        await Run();
        if (reader == null) { Close(); return; }
        if (Environment.GetCommandLineArgs().Contains("--observe-resume")) { await ReportRecovery(); return; }
        if (Environment.GetCommandLineArgs().Contains("--verify-recovery")) { await VerifyRecovery(); return; }
        if (Environment.GetCommandLineArgs().Contains("--verify-audio")) { await VerifyAudio(); return; }
        for (int i = 0; i < 8; i++)
        {
            await Task.Delay(1000); if (closed) return; if (reader == null) { Close(); return; }
            Log($"received={received} presented={shown} hold={paused} samples={sound?.Samples} L={sound?.Left} R={sound?.Right} gain={sound?.Gain} resets={sound?.Resets}");
            if (i == 0 || i == 1) { Full(null, null); Log("presenter " + AppWindow.Presenter.Kind); }
            if (i == 1 || i == 6) await still!.SaveAsync(Path.Combine(VerificationDirectory(), "frame" + i + ".png"), CanvasBitmapFileFormat.Png);
            if (i == 2 || i == 4) Toggle(null, null);
            if (i == 5 || i == 6) Mute(null, null); if (i == 6) Menu(true); if (i == 7) Menu(false);
        }
        Log($"pairDiff={sound?.PairDiff} adjacentDiff={sound?.NextDiff}"); Log("completed"); Close();
    }
}
