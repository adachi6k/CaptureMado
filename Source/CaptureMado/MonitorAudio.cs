using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using System;
using System.Runtime.InteropServices;

namespace CaptureMado;

sealed partial class MonitorAudio : IDisposable
{
    readonly WasapiCapture input;
    readonly WasapiOut output;
    readonly MMDevice device;
    readonly BufferedWaveProvider buffer;
    readonly VolumeSampleProvider level;
    public volatile float Left, Right;
    public long Samples, Resets;
    public string Description => buffer.WaveFormat.SampleRate / 1000.0 + " kHz  " + buffer.WaveFormat.Channels + " ch" + (corrected ? "  MS2109" : "");
    readonly bool corrected;
    public double PairDiff, NextDiff;
    float previous;
    public float Gain { get => level.Volume; set => level.Volume = value; }
    public event Action<string>? Failure;
    volatile bool closed;
    public MonitorAudio(string id, float gain, bool fix)
    {
        using var devices = new MMDeviceEnumerator();
        device = devices.GetDevice(id);
        input = new WasapiCapture(device, true, 30);
        output = new WasapiOut(AudioClientShareMode.Shared, true, 40);
        try
        {
            var wf = input.WaveFormat;
            corrected = fix && wf.SampleRate == 96000 && wf.Channels == 1 && wf.BitsPerSample == 32 && wf.Encoding == WaveFormatEncoding.IeeeFloat;
            // MS2109 exposes alternating stereo samples in one 96 kHz stream.
            if (corrected) wf = WaveFormat.CreateIeeeFloatWaveFormat(48000, 2);
            buffer = new BufferedWaveProvider(wf) { BufferDuration = TimeSpan.FromMilliseconds(300), DiscardOnBufferOverflow = true };
            level = new VolumeSampleProvider(buffer.ToSampleProvider()) { Volume = gain };
            output.Init(level);
            input.DataAvailable += Receive;
            input.RecordingStopped += (_, e) => { if (!closed) Failure?.Invoke(e.Exception?.Message ?? Ui.AudioStopped); };
            output.PlaybackStopped += (_, e) => { if (!closed) Failure?.Invoke(e.Exception?.Message ?? Ui.OutputStopped); };
            input.StartRecording(); output.Play();
        }
        catch { Dispose(); throw; }
    }
    void Receive(object? sender, WaveInEventArgs e)
    {
        if (closed) return;
        var wf = buffer.WaveFormat;
        float l = 0, r = 0;
        var data = e.Buffer.AsSpan(0, e.BytesRecorded);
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
        Left = l; Right = r; Samples += e.BytesRecorded / wf.BlockAlign;
        if (buffer.BufferedDuration.TotalMilliseconds > 90) { buffer.ClearBuffer(); Resets++; }
        buffer.AddSamples(e.Buffer, 0, e.BytesRecorded);
    }
    public void Dispose()
    {
        closed = true; CancelRequest(); input.DataAvailable -= Receive; input.Dispose(); output.Dispose(); device.Dispose();
    }
}
