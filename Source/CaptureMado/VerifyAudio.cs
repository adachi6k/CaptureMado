using System;
using NAudio.Wave;
using System.Threading.Tasks;

namespace CaptureMado;

sealed partial class MonitorAudio
{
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
    async Task VerifyAudio()
    {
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
            await WaitFor(() => shown > 5 && sound?.Samples > 0);
            foreach (var side in new[] { AudioSide.Input, AudioSide.Output })
            {
                if (side == AudioSide.Output) Mute(null, null);
                float expectedGain = Gain;
                var original = sound!;
                int before = shown;
                await Task.Run(() => original.StopForVerification(side));
                await WaitFor(() => retrying == side && AudioWarning.Visibility == On &&
                    AudioWarningText.Text == (side == AudioSide.Input ? Ui.InputRetry : Ui.OutputRetry));
                int warning = shown;
                await Task.Delay(600);
                int during = shown;
                await WaitFor(() => sound != null && sound != original && sound.IsPlaying && sound.Samples > 4800);
                if (reader != video || during <= warning || shown <= during ||
                    AudioWarning.Visibility != Off || sound!.Gain != expectedGain)
                    throw new InvalidOperationException("Video or audio did not recover");
                Log($"PASS {side} frames={before}/{warning}/{during}/{shown} samples={sound.Samples} gain={sound.Gain}");
            }
            Mute(null, null);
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
        finally { if (!closed) Close(); }
    }
}
