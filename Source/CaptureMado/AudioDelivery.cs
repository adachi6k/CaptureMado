using System;
using System.Threading;

namespace CaptureMado;

// One write per nonempty NAudio callback. A callback can batch several WASAPI packets.
internal sealed class AudioDelivery(long startMs)
{
    internal const int TimeoutMs = 5000;
    long last = startMs, count;
    internal long Count => Interlocked.Read(ref count);
    internal long Last => Interlocked.Read(ref last);

    internal void Record(int bytes, long now)
    {
        if (bytes <= 0) return;
        Interlocked.Exchange(ref last, now);
        Interlocked.Increment(ref count);
    }

    internal int Remaining(long now) => (int)Math.Clamp(TimeoutMs - (now - Last), 0, TimeoutMs);

    // Do not reset the backoff just because opening the endpoint succeeded.
    internal bool Stable(long started) => Count > 0 && Last - started >= TimeoutMs;
}
