using System;
using System.Threading;
using System.Threading.Tasks;

namespace CaptureMado;

public sealed partial class MainWindow
{
    CancellationTokenSource? audioLife;
    Task audioLoop = Task.CompletedTask;
    AudioSide? retrying;

    void RefreshAudioWarning()
    {
        AudioWarningText.Text = retrying switch
        {
            AudioSide.Input => Ui.InputRetry,
            AudioSide.Output => Ui.OutputRetry,
            _ => ""
        };
        AudioWarning.Visibility = retrying == null ? Off : On;
    }

    void StopAudio()
    {
        if (sound != null) { sound.Gain = 0; sound.CancelRequest(); sound = null; }
        audioLife?.Cancel();
        audioLife = null;
        retrying = null;
        RefreshAudioWarning();
    }

    void StartAudio()
    {
        StopAudio();
        if (Microphone.SelectedIndex <= 0) return;
        string id = audioIds[Microphone.SelectedIndex];
        bool fix = Stereo.Visibility == On && Stereo.IsChecked == true &&
            Microphone.SelectedItem.ToString()!.Contains("USB Digital Audio", StringComparison.OrdinalIgnoreCase);
        Log("audio " + Microphone.SelectedItem);
        audioLife = new();
        audioLoop = MonitorAudioAsync(audioLoop, audioLife, id, fix);
    }

    async Task MonitorAudioAsync(Task previous, CancellationTokenSource life, string id, bool fix)
    {
        var token = life.Token;
        try
        {
            // Serialize teardown and opening. Only WASAPI work leaves the UI thread.
            await previous;
            int delay = 1;
            AudioSide? lastFailure = null;
            while (!token.IsCancellationRequested)
            {
                MonitorAudio? session = null;
                bool faulted = false;
                AudioFailure failure;
                try
                {
                    session = await Task.Run(() => new MonitorAudio(id, fix), token);
                    token.ThrowIfCancellationRequested();
                    sound = session;
                    retrying = null;
                    RefreshAudioWarning();
                    Update();
                    Log($"audio connected {session.InputFormat} -> {session.Description}");
                    long startedAt = Now;
                    failure = await session.WaitForFailure(token);
                    faulted = true;
                    if (session.Delivery.Stable(startedAt)) delay = 1;
                }
                catch (AudioFailure error) { failure = error; faulted = true; }
                finally
                {
                    // Invalidate the grant before yielding to WASAPI teardown. Ignore superseded sessions.
                    if (faulted && !token.IsCancellationRequested) Revoke();
                    if (session != null)
                    {
                        session.Gain = 0;
                        session.CancelRequest();
                        if (sound == session) sound = null;
                        await Task.Run(session.Dispose);
                    }
                }
                token.ThrowIfCancellationRequested();
                if (failure.Side != lastFailure) delay = 1;
                lastFailure = failure.Side;
                if (retrying != failure.Side)
                {
                    retrying = failure.Side;
                    RefreshAudioWarning();
                    Update();
                    Log(AudioWarningText.Text + " " + (failure.InnerException?.Message ?? failure.Message));
                }
                Log($"audio retry {failure.Side} delay={delay}s");
                await Task.Delay(TimeSpan.FromSeconds(delay), token);
                delay = Math.Min(8, delay * 2);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        finally { life.Dispose(); }
    }
}
