using System;
using System.IO;
using System.Threading.Tasks;

namespace CaptureMado;

public sealed partial class MainWindow
{
    // Interactive check. Only the user can grant access. No media or device details in this report.
    async Task VerifyAi()
    {
        string path = Path.Combine(VerificationDirectory(), "ai-check.txt");
        void Report(string message) => File.AppendAllText(path, message + Environment.NewLine);
        async Task WaitFor(Func<bool> condition, int seconds = 20)
        {
            long deadline = Now + seconds * 1000;
            while (!condition())
            {
                if (closed) throw new OperationCanceledException();
                if (Now >= deadline) throw new TimeoutException();
                await Task.Delay(50);
            }
        }
        bool Ready() => !busy && reconnect == null && reader != null && shown > 5 &&
            sound != null && sound.IsPlaying && sound.Samples > 4800;
        void CheckOff(string phase)
        {
            if (Access || Master.IsOn || AiBadge.Visibility != Off || lastAccess != null)
                throw new InvalidOperationException("permission still active");
            if (reader != null)
            {
                Menu(true);
                if (MainList.Visibility != On || AiSettings.Visibility != On || !Master.IsEnabled)
                    throw new InvalidOperationException("settings unavailable");
            }
            Report("PASS off " + phase);
        }
        async Task Grant(string phase)
        {
            Report("Waiting for manual grant " + phase);
            await WaitFor(() => Access, 600);
            if (AiBadge.Visibility != On || !Master.IsOn) throw new InvalidOperationException("missing badge");
            Menu(false);
        }
        try
        {
            File.WriteAllText(path, "Interactive AI check" + Environment.NewLine);
            muted = true;
            await Run();
            await WaitFor(Ready);
            CheckOff("startup");
            await Grant("MCP");
            await WaitFor(() => !Access && !recording, 600);
            CheckOff("manual revoke");

            await Grant("audio stop");
            var original = sound!;
            await Task.Run(() => original.StopForVerification(AudioSide.Input));
            await WaitFor(() => retrying == AudioSide.Input);
            CheckOff("audio failure");
            await WaitFor(() => Ready() && sound != original);
            CheckOff("audio recovery");

            await Grant("video reconnect");
            var video = reader;
            RequestReconnect();
            CheckOff("video loss");
            await WaitFor(() => Ready() && reader != video);
            CheckOff("video recovery");

            await Grant("disconnect");
            Stop(this, new Microsoft.UI.Xaml.RoutedEventArgs());
            CheckOff("disconnect");
            await Run();
            await WaitFor(Ready);
            CheckOff("playback");
            Report("Ready for manual grant and restart");
        }
        catch (OperationCanceledException) when (closed) { }
        catch (Exception ex)
        {
            if (!closed) Revoke();
            Report("FAIL " + ex.GetType().Name);
        }
    }
}
