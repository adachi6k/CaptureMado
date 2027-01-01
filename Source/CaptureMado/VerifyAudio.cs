using System;
using NAudio.Wave;
using System.Threading.Tasks;

namespace CaptureMado;

sealed partial class MonitorAudio
{
    volatile bool silenceForTest, dropForTest;
    internal sealed class Peaks { internal volatile float Left, Right; }
    internal volatile Peaks? Measurement;
    internal void SilenceForVerification(bool enabled) => silenceForTest = enabled;
    internal void DropForVerification() => dropForTest = true;
    internal bool IsPlaying => output.PlaybackState == PlaybackState.Playing;
    // Exercise the real NAudio stop events without changing Windows device settings.
    internal void StopForVerification(AudioSide side)
    {
        if (side == AudioSide.Input) input.StopRecording();
        else output.Stop();
    }
}

public sealed partial class MainWindow
{
    async Task LogAudioWindow(string phase, int duration)
    {
        var session = sound ?? throw new InvalidOperationException("Audio unavailable");
        long packets = session.Delivery.Count, frames = session.Samples, start = Now;
        var peaks = new MonitorAudio.Peaks();
        session.Measurement = peaks;
        while (Now - start < duration)
        {
            await Task.Delay(10);
            if (closed || session != sound || !session.IsPlaying)
                throw new InvalidOperationException("Audio session changed during " + phase);
        }
        session.Measurement = null;
        float left = peaks.Left, right = peaks.Right;
        Log($"{phase} ms={Now-start} callbacks={session.Delivery.Count-packets} frames={session.Samples-frames} peakL={left:F6} peakR={right:F6} resets={session.Resets} video={shown}");
        if (session.Delivery.Count == packets || session.Samples == frames)
            throw new InvalidOperationException("No PCM during " + phase);
        if (phase == "silent" && (left != 0 || right != 0))
            throw new InvalidOperationException("Nonzero sample during silence");
    }

    bool advanceAudioTest;
    async Task VerifyAudio()
    {
        bool keepOpen = false;
        async Task WaitFor(Func<bool> ready)
        {
            long deadline = Now + 12000;
            while (!ready())
            {
                if (closed || reader == null || Now > deadline) throw new TimeoutException();
                await Task.Delay(50);
            }
        }
        try
        {
            var video = reader;
            if (video == null) throw new InvalidOperationException("No video reader");
            await WaitFor(() => shown > 5 && sound?.Samples > 0);
            bool live = audioCheck && Environment.GetCommandLineArgs().Contains("--audio-live");
            await LogAudioWindow("source", 1000);
            var first = sound!;
            first.SilenceForVerification(true);
            await Task.Delay(200);
            await LogAudioWindow("silent", 6500);
            first.SilenceForVerification(false);
            if (sound != first || retrying != null) throw new InvalidOperationException("Retry during silence");
            Log("PASS silent PCM");
            foreach (string test in new[] { "Stall", "Input", "Output" })
            {
                var side = test == "Output" ? AudioSide.Output : AudioSide.Input;
                if (side == AudioSide.Output && !audioCheck) Mute(null, null);
                float expectedGain = Gain;
                var original = sound!;
                int before = shown;
                long startFault = Now;
                if (test == "Stall") original.DropForVerification();
                else await Task.Run(() => original.StopForVerification(side));
                await WaitFor(() => retrying == side && AudioWarning.Visibility == On &&
                    AudioWarningText.Text == (side == AudioSide.Input ? Ui.InputRetry : Ui.OutputRetry));
                long warned = Now;
                if (test == "Stall" && warned - original.Delivery.Last < AudioDelivery.TimeoutMs)
                    throw new InvalidOperationException("Early timeout");
                int warning = shown;
                await Task.Delay(600);
                int during = shown;
                await WaitFor(() => sound != null && sound != original && sound.IsPlaying && sound.Samples > 4800);
                if (reader != video || during <= warning || shown <= during ||
                    AudioWarning.Visibility != Off || sound!.Gain != expectedGain)
                    throw new InvalidOperationException("Video or audio did not recover");
                if (Access) throw new InvalidOperationException("AI permission survived recovery");
                Log($"PASS {test} warningMs={warned-startFault} recoveryMs={Now-startFault} frames={before}/{warning}/{during}/{shown} samples={sound.Samples} gain={sound.Gain}");
                await LogAudioWindow(test + " recovered", 1000);
                if (live && test != "Stall")
                {
                    Log("Waiting for manual verification after " + test);
                    if (side == AudioSide.Output) { keepOpen = true; return; }
                    while (!closed && sound != null && !advanceAudioTest) await Task.Delay(100);
                    if (closed || sound == null) return;
                }
            }
            if (!audioCheck) Mute(null, null);
            // A missing input must never fall back to another microphone.
            StopAudio();
            audioLife = new();
            audioLoop = MonitorAudioAsync(audioLoop, audioLife, "missing-verification-input", false);
            await WaitFor(() => retrying == AudioSide.Input);
            int start = shown;
            await Task.Delay(1500);
            if (shown <= start || sound != null || retrying != AudioSide.Input)
                throw new InvalidOperationException("Unexpected input fallback");
            Log($"PASS unavailable input frames={start}/{shown}");
            StopAudio();
            await audioLoop;
            await Task.Delay(2200);
            if (sound != null || retrying != null || reader != video) throw new InvalidOperationException("Retry after stop");
            Log("PASS cancel pending retry");
        }
        catch (Exception e) { Log("FAIL " + e); }
        finally { if (!keepOpen && !closed) Close(); }
    }
}
