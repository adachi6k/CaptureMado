using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace CaptureMado;

enum AudioSide { Input, Output }

sealed class AudioFailure(AudioSide side, Exception? cause) : Exception(side.ToString(), cause)
{
    public AudioSide Side => side;
}

sealed partial class MonitorAudio : IDisposable
{
    readonly WasapiCapture input;
    readonly WasapiOut output;
    readonly MMDevice device;
    readonly BufferedWaveProvider buffer;
    readonly VolumeSampleProvider level;
    public volatile float Left, Right;
    public long Samples, Resets;
    internal readonly AudioDelivery Delivery;
    internal string InputFormat => input.WaveFormat.ToString();
    public string Description => buffer.WaveFormat.SampleRate / 1000.0 + " kHz  " + buffer.WaveFormat.Channels + " ch" + (corrected ? "  MS2109" : "");
    readonly bool corrected;
    public double PairDiff, NextDiff;
    float previous;
    public float Gain { get => level.Volume; set => level.Volume = value; }
    readonly TaskCompletionSource<AudioFailure> stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public async Task<AudioFailure> WaitForFailure(CancellationToken token)
    {
        while (true)
        {
            token.ThrowIfCancellationRequested();
            if (stopped.Task.IsCompleted) return await stopped.Task;
            int remaining = Delivery.Remaining(Environment.TickCount64);
            if (remaining == 0) return new(AudioSide.Input, new TimeoutException("No audio packets"));
            try { return await stopped.Task.WaitAsync(TimeSpan.FromMilliseconds(remaining), token); }
            catch (TimeoutException) { /* Recheck the most recent delivery. */ }
        }
    }
    volatile bool closed;
    public MonitorAudio(string id, bool fix)
    {
        var side = AudioSide.Input;
        try
        {
            using var devices = new MMDeviceEnumerator();
            device = devices.GetDevice(id);
            input = new WasapiCapture(device, true, 30);
            var wf = input.WaveFormat;
            corrected = fix && wf.SampleRate == 96000 && wf.Channels == 1 && wf.BitsPerSample == 32 && wf.Encoding == WaveFormatEncoding.IeeeFloat;
            // MS2109 exposes alternating stereo samples in one 96 kHz stream.
            if (corrected) wf = WaveFormat.CreateIeeeFloatWaveFormat(48000, 2);
            buffer = new BufferedWaveProvider(wf) { BufferDuration = TimeSpan.FromMilliseconds(300), DiscardOnBufferOverflow = true };
            // Stay silent until the UI confirms that this session is still current.
            level = new VolumeSampleProvider(buffer.ToSampleProvider()) { Volume = 0 };
            side = AudioSide.Output;
            output = new WasapiOut(AudioClientShareMode.Shared, true, 40);
            output.Init(level);
            input.DataAvailable += Receive;
            input.RecordingStopped += (_, e) => stopped.TrySetResult(new(AudioSide.Input, e.Exception));
            output.PlaybackStopped += (_, e) => stopped.TrySetResult(new(AudioSide.Output, e.Exception));
            side = AudioSide.Input;
            Delivery = new AudioDelivery(Environment.TickCount64);
            input.StartRecording();
            side = AudioSide.Output;
            output.Play();
        }
        catch (Exception e) { Dispose(); throw new AudioFailure(side, e); }
    }
    void Receive(object? sender, WaveInEventArgs e)
    {
        if (closed || e.BytesRecorded == 0 || dropForTest) return;
        Delivery.Record(e.BytesRecorded, Environment.TickCount64);
        var wf = buffer.WaveFormat;
        float l = 0, r = 0;
        var data = e.Buffer.AsSpan(0, e.BytesRecorded);
        if (silenceForTest) data.Clear();
        if (wf.BitsPerSample == 32)
        {
            var v = MemoryMarshal.Cast<byte, float>(data);
            for (int i = 0; i + wf.Channels <= v.Length; i += wf.Channels)
            {
                if (corrected) { PairDiff += Math.Abs(v[i] - v[i + 1]); NextDiff += Math.Abs(previous - v[i]); previous = v[i + 1]; }
                l = Math.Max(l, Math.Abs(v[i])); r = Math.Max(r, Math.Abs(v[i + Math.Min(1, wf.Channels - 1)]));
            }
        }
        else if (wf.BitsPerSample == 16)
        {
            var v = MemoryMarshal.Cast<byte, short>(data);
            for (int i = 0; i + wf.Channels <= v.Length; i += wf.Channels)
            {
                l = Math.Max(l, Math.Abs(v[i] / 32768f)); r = Math.Max(r, Math.Abs(v[i + Math.Min(1, wf.Channels - 1)] / 32768f));
            }
        }
        System.Threading.Volatile.Read(ref request)?.Push(data, wf.BitsPerSample);
        if (Measurement is { } peaks)
        {
            peaks.Left = Math.Max(peaks.Left, l);
            peaks.Right = Math.Max(peaks.Right, r);
        }
        Left = l; Right = r; Interlocked.Add(ref Samples, e.BytesRecorded / wf.BlockAlign);
        if (buffer.BufferedDuration.TotalMilliseconds > 90) { buffer.ClearBuffer(); Resets++; }
        buffer.AddSamples(e.Buffer, 0, e.BytesRecorded);
    }
    public void Dispose()
    {
        closed = true;
        CancelRequest();
        if (input != null) input.DataAvailable -= Receive;
        // Invalidated endpoints can also fail during teardown. Always release both sides.
        ReleaseDevice(input);
        ReleaseDevice(output);
        ReleaseDevice(device);
    }
    static void ReleaseDevice(IDisposable? item)
    {
        try { item?.Dispose(); }
        catch (Exception e) { System.Diagnostics.Debug.WriteLine(e); }
    }
}
