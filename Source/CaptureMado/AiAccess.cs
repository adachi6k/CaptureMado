using System;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.Storage.Streams;
using Windows.Graphics.Imaging;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Linq;

namespace CaptureMado;

public sealed partial class MainWindow
{
    readonly CancellationTokenSource appLife = new();
    CancellationTokenSource? permission;
    bool recording;
    int badgeOp;
    string CaptureKind => badgeOp == 1 ? Ui.Video : badgeOp == 2 ? Ui.Audio : Ui.Level;
    long badgeUntil;
    DateTimeOffset? lastAccess;
    bool Access => permission != null;
    void AccessChanged(object sender, RoutedEventArgs e)
    {
        if (!Master.IsOn || reader == null || busy) { Revoke(); return; }
        permission ??= new();
        AiBadge.Visibility = On;
        IdleBadge();
    }
    void Revoke()
    {
        var old = permission; permission = null;
        lastAccess = null;
        old?.Cancel(); old?.Dispose();
        if (Master.IsOn) Master.IsOn = false;
        AiBadge.Visibility = Off; badgeUntil = 0; Title = "CaptureMado";
    }
    void Deny(object sender, RoutedEventArgs e) => Revoke();
    void IdleBadge()
    {
        Title = "CaptureMado"; AiText.Text = Ui.AiAllowed;
        AiBadge.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(235, 12, 77, 70));
    }
    void Mark(string label)
    {
        AiBadge.Visibility = On;
        Title = "CaptureMado  •  " + label; AiText.Text = label + "   ×";
        AiBadge.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 175, 50, 16));
    }
    static object Text(string v) => new { type = "text", text = v };
    static object Fail(string reason) => new { isError = true, content = new[] { Text(reason) } };
    sealed record Answer(object Data, CancellationToken Permission);
    async Task Listen()
    {
        var life = appLife.Token;
        var name = MonitorEndpoint.PipeName;
        while (!life.IsCancellationRequested)
        {
            try
            {
                using var pipe = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await pipe.WaitForConnectionAsync(life);
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(life);
                timeout.CancelAfter(10500);
                var req = new byte[2];
                await pipe.ReadExactlyAsync(req, timeout.Token);
                var tcs = new TaskCompletionSource<Answer>(TaskCreationOptions.RunContinuationsAsynchronously);
                if (!DispatcherQueue.TryEnqueue(async () =>
                {
                    try { tcs.TrySetResult(await Capture(req[0], req[1], timeout.Token)); }
                    catch (Exception ex) { tcs.TrySetResult(new(Fail("Capture failed: " + ex.GetType().Name), default)); }
                })) return;
                var result = await tcs.Task.WaitAsync(timeout.Token);
                using var send = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token, result.Permission);
                var json = JsonSerializer.SerializeToUtf8Bytes(result.Data);
                send.Token.ThrowIfCancellationRequested();
                await pipe.WriteAsync(json, send.Token);
                await pipe.WriteAsync(new byte[] { 10 }, send.Token);
                await pipe.FlushAsync(send.Token);
                await pipe.ReadExactlyAsync(new byte[1], send.Token);
            }
            catch (Exception) when (!life.IsCancellationRequested) { await Task.Delay(150); }
            catch (Exception) { break; }
        }
    }
    async Task<Answer> Capture(int op, int seconds, CancellationToken timeout)
    {
        if (!Access || reader == null || closed || busy) return new(Fail("AI_ACCESS_DENIED: enable AI access in CaptureMado while playing."), default);
        var access = permission!.Token;
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(access, timeout);
        var ct = linked.Token;
        ct.ThrowIfCancellationRequested();
        if (op == 0) return new(new { content = new[] { Text(JsonSerializer.Serialize(new { allowed = true, paused, mode, fps, callbackFps, audio = sound?.Description, muted, lastAccess })) } }, access);
        if (op < 1 || op > 3 || seconds < 1 || seconds > 5 || recording) return new(Fail("Invalid or busy"), default);
        if (op != 1 && (paused || sound == null)) return new(Fail("Audio unavailable during hold or without audio input"), default);
        if (op == 1 && (shown == 0 || bytes == null || (!paused && Now - lastFrame > 1500))) return new(Fail("No fresh video frame"), default);
        recording = true;
        badgeOp = op;
        try
        {
            Mark(Ui.Capturing + CaptureKind);
            await Task.Delay(200, ct);
            var utc = DateTimeOffset.UtcNow;
            object data;
            if (op == 1)
            {
                var frame = bytes!.ToArray();
                var size = still!.SizeInPixels;
                int number = shown; bool held = paused;
                var png = await Task.Run(async () =>
                {
                    using var stream = new InMemoryRandomAccessStream();
                    var enc = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
                    enc.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, size.Width, size.Height, 96, 96, frame);
                    await enc.FlushAsync(); stream.Seek(0);
                    using var r = new DataReader(stream); var len = (uint)stream.Size; await r.LoadAsync(len);
                    var buf = new byte[len]; r.ReadBytes(buf); return Convert.ToBase64String(buf);
                }, ct);
                data = new { content = new object[] { Text(JsonSerializer.Serialize(new { utc, number, held, width = size.Width, height = size.Height })), new { type = "image", mimeType = "image/png", data = png } } };
            }
            else
            {
                if (paused || sound == null) throw new OperationCanceledException();
                var samples = await sound.Observe(seconds, ct);
                data = await Task.Run(() => samples.Encode(utc, op == 2), ct);
            }
            ct.ThrowIfCancellationRequested();
            lastAccess = DateTimeOffset.Now;
            return new(data, access);
        }
        catch (OperationCanceledException) when (access.IsCancellationRequested)
        {
            return new(Fail("AI_ACCESS_DENIED: access revoked during capture."), default);
        }
        finally
        {
            recording = false;
            if (!access.IsCancellationRequested && Access)
            {
                badgeUntil = Now + 3200;
                Mark(Ui.Captured + CaptureKind);
            }
        }
    }
}
