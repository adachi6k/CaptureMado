using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Windows.Media.Capture.Frames;

namespace CaptureMado;

public sealed partial class MainWindow
{
    // Keep the callback alive until Windows has unregistered it.
    delegate uint PowerCallback(nint context, uint kind, nint data);
    [StructLayout(LayoutKind.Sequential)]
    struct Subscription { public nint Callback, Context; }
    [DllImport("powrprof.dll")]
    static extern uint PowerRegisterSuspendResumeNotification(uint flags, ref Subscription receiver, out nint handle);
    [DllImport("powrprof.dll")]
    static extern uint PowerUnregisterSuspendResumeNotification(nint handle);
    const uint Suspend = 4, ResumeUser = 7, ResumeAutomatic = 18;
    PowerCallback? powerCallback;
    nint powerHandle;

    void WatchPower()
    {
        var queue = DispatcherQueue;
        powerCallback = (_, kind, _) =>
        {
            queue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.High, () => PowerChanged(kind));
            return 0;
        };
        var subscription = new Subscription { Callback = Marshal.GetFunctionPointerForDelegate(powerCallback) };
        uint result = PowerRegisterSuspendResumeNotification(2 /* DEVICE_NOTIFY_CALLBACK */, ref subscription, out powerHandle);
        Log($"power registration={result}");
    }

    // UI thread only. Retain the exact source identity, not a name or enumeration order.
    sealed record ResumeTarget(string GroupId, string FormatLabel, bool Hold);
    ResumeTarget? reconnect;
    bool sleeping;
    int generation, retrySeconds = 1;
    long retryAt;

    void PowerChanged(uint kind)
    {
        if (closed) return;
        Log($"power event={kind}");
        if (kind == Suspend)
        {
            sleeping = true;
            RequestReconnect();
        }
        else if (kind == ResumeAutomatic || (kind == ResumeUser && sleeping))
        {
            sleeping = false;
            RequestReconnect();
        }
    }

    void RequestReconnect()
    {
        if (closed) return;
        if (reconnect == null)
        {
            if (reader == null) return;
            reconnect = new(cameras[Camera.SelectedIndex].Id, mode, paused);
        }
        generation++;
        Revoke();
        StopAudio();
        Panel.Visibility = Off;
        Reconnecting.Visibility = On;
        retryAt = Now + 1000;
        retrySeconds = 1;
        if (!busy) Release();
    }

    void RetryFailed()
    {
        Release();
        retryAt = Now + retrySeconds * 1000;
        retrySeconds = Math.Min(8, retrySeconds * 2);
    }

    void CancelReconnect(object sender, RoutedEventArgs e)
    {
        generation++;
        reconnect = null;
        Reconnecting.Visibility = Off;
        if (!busy) Release();
        Menu(true);
    }

    async Task RefreshGroup(string id)
    {
        var groups = await MediaFrameSourceGroup.FindAllAsync();
        var group = groups.FirstOrDefault(g => g.Id == id);
        if (group == null) throw new InvalidOperationException("Waiting for the selected video device");
        cameras[Camera.SelectedIndex] = group;
    }
}
