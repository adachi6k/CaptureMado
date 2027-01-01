using System;
using System.Threading;
using System.Threading.Tasks;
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
