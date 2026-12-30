using System;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.IO;
using NAudio.Wave;

namespace CaptureMado;

sealed partial class MonitorAudio
{
    AudioRequest? request;
    public async Task<AudioRequest> Observe(int seconds, CancellationToken token)
    {
        var format = buffer.WaveFormat;
        if (format.Encoding != WaveFormatEncoding.IeeeFloat && format.BitsPerSample != 16) throw new NotSupportedException();
        var r = new AudioRequest(format.SampleRate, format.Channels, seconds);
        if (Interlocked.CompareExchange(ref request, r, null) != null) throw new InvalidOperationException();
        try { await r.Done.Task.WaitAsync(TimeSpan.FromSeconds(seconds + 2), token); return r; }
        finally { Interlocked.CompareExchange(ref request, null, r); }
    }
    public void CancelRequest() => Interlocked.Exchange(ref request, null)?.Done.TrySetCanceled();
}
sealed class AudioRequest(int rate, int channels, int seconds)
{
    public readonly TaskCompletionSource Done = new(TaskCreationOptions.RunContinuationsAsynchronously);
    readonly short[] pcm = new short[rate * channels * seconds];
    int count;
    public void Push(ReadOnlySpan<byte> data, int bits)
    {
        if (count >= pcm.Length) return;
        if (bits == 32)
        {
            var src = MemoryMarshal.Cast<byte, float>(data);
            int n = Math.Min(src.Length, pcm.Length - count);
            for (int i = 0; i < n; i++) pcm[count++] = (short)Math.Clamp(Math.Round(src[i] * 32768d), -32768, 32767);
        }
        else
        {
            var src = MemoryMarshal.Cast<byte, short>(data);
            int n = Math.Min(src.Length, pcm.Length - count); src[..n].CopyTo(pcm.AsSpan(count)); count += n;
        }
        if (count == pcm.Length) Done.TrySetResult();
    }
    static double? Db(double x) => x > 0 ? Math.Round(20 * Math.Log10(x), 2) : null;
    public object Encode(DateTimeOffset utc, bool include)
    {
        var rms = new double?[channels]; var peak = new double?[channels];
        for (int c = 0; c < channels; c++)
        {
            double sum = 0, max = 0;
            for (int i = c; i < count; i += channels) { double v = pcm[i] / 32768d; sum += v * v; max = Math.Max(max, Math.Abs(v)); }
            rms[c] = Db(Math.Sqrt(sum * channels / count)); peak[c] = Db(max);
        }
        var text = new { type = "text", text = JsonSerializer.Serialize(new { utc, rate, channels, seconds, rms_dBFS = rms, peak_dBFS = peak }) };
        if (!include) return new { content = new[] { text } };
        using var s = new MemoryStream();
        using var w = new BinaryWriter(s);
        w.Write("RIFF"u8); w.Write(36 + count * 2); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1);
        w.Write((short)channels); w.Write(rate); w.Write(rate * channels * 2); w.Write((short)(channels * 2)); w.Write((short)16);
        w.Write("data"u8); w.Write(count * 2); w.Write(MemoryMarshal.AsBytes(pcm.AsSpan()));
        return new { content = new object[] { text, new { type = "audio", mimeType = "audio/wav", data = Convert.ToBase64String(s.ToArray()) } } };
    }
}
