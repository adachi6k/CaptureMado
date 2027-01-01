using System;
using System.Threading.Tasks;

namespace CaptureMado;

public sealed partial class MainWindow
{
    async Task ReportRecovery()
    {
        var current = reader;
        await Task.Delay(3000);
        if (closed || current != reader || reader == null) return;
        Log($"monitor {mode} frames={shown} audio={sound?.Description} samples={sound?.Samples} playing={sound?.IsPlaying} AI={Access}");
    }

    // Exercise the registered callback without suspending the PC or sending system messages.
    async Task VerifyRecovery()
    {
        bool inspect = false;
        async Task WaitFor(Func<bool> condition)
        {
            long deadline = Now + 20000;
            while (!condition())
            {
                if (closed || Now >= deadline) throw new TimeoutException();
                await Task.Delay(50);
            }
        }
        void CheckAccessRow()
        {
            Menu(true);
            if (MainList.Visibility != On || AiSettings.Visibility != On || !Master.IsEnabled ||
                Master.IsOn || Access || AiBadge.Visibility != Off)
                throw new InvalidOperationException("AI access row or permission after reconnect");
            Log("PASS AI access row visible, enabled, permission off");
            Menu(false);
        }
        bool Ready() => !busy && reconnect == null && reader != null && shown > 0 &&
            sound != null && sound.IsPlaying && sound.Samples > 4800;
        void Power(uint kind) => powerCallback!(0, kind, 0);
        try
        {
            if (powerHandle == 0) throw new InvalidOperationException("Missing Windows power subscription");
            await WaitFor(Ready);
            var original = reader;
            var initialSound = sound;
            var group = cameras[Camera.SelectedIndex].Id;
            var audio = audioIds[Microphone.SelectedIndex];
            var selected = mode;
            var stereo = Stereo.IsChecked;
            double volume = Volume.Value;
            Mute(null, null);
            Power(Suspend);
            await WaitFor(() => sleeping && reader == null && sound == null && audioLoop.IsCompleted);
            if (Access || Reconnecting.Visibility != On) throw new InvalidOperationException("Suspend state");
            Log("PASS suspend released streams");
            Power(ResumeAutomatic);
            Power(ResumeUser);
            await WaitFor(Ready);
            if (reader == original || sound == initialSound || group != cameras[Camera.SelectedIndex].Id ||
                audio != audioIds[Microphone.SelectedIndex] || selected != mode || !muted || sound!.Gain != 0 ||
                Volume.Value != volume || Stereo.IsChecked != stereo || Access || Reconnecting.Visibility != Off)
                throw new InvalidOperationException("Session state mismatch");
            await Task.Delay(1000);
            CheckAccessRow();
            Log($"PASS resume {mode} frames={shown} samples={sound.Samples} gain={sound.Gain}");
            Mute(null, null);
            Toggle(null, null);
            Power(Suspend);
            await WaitFor(() => sleeping);
            Power(ResumeAutomatic);
            await WaitFor(Ready);
            if (!paused || sound!.Gain != 0) throw new InvalidOperationException("Hold lost");
            Log("PASS hold");
            Toggle(null, null);
            await WaitFor(() => shown > 5);
            original = reader;
            await reader!.StopAsync();
            await WaitFor(() => reader != original && Ready());
            CheckAccessRow();
            Log($"PASS video stall frames={shown} samples={sound!.Samples} gain={sound.Gain}");
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--inspect-reconnected") >= 0)
            {
                Menu(true);
                inspect = true;
                return;
            }
            RequestReconnect();
            CancelReconnect(this, new Microsoft.UI.Xaml.RoutedEventArgs());
            await Task.Delay(1500);
            if (reader != null || sound != null || reconnect != null) throw new InvalidOperationException("Unexpected reopen");
            Log("PASS cancellation");
        }
        catch (Exception e) { Log("FAIL " + e); }
        finally { if (!closed && !inspect) Close(); }
    }
}
