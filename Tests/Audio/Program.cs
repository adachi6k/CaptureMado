using CaptureMado;
using System.Runtime.InteropServices;
using System.Text.Json;

static void Require(bool ok, string description)
{
    if (!ok) throw new Exception(description);
    Console.WriteLine("PASS " + description);
}
var clock = new AudioDelivery(100);
Require(clock.Remaining(5099) == 1 && clock.Remaining(5100) == 0 && !clock.Stable(5100), "no first packet");
clock.Record(3840, 5123);
clock.Record(0, 9000);
Require(clock.Count == 1 && clock.Remaining(10122) == 1 && clock.Remaining(10123) == 0, "empty callback cannot mask a stall");
Require(!clock.Stable(124) && clock.Stable(123), "retry reset uses delivery time");

const int rate = 48000;
foreach (bool silent in new[] { false, true })
{
    var observation = new AudioRequest(rate, 2, 2);
    var pcm = new float[960];
    var delivery = new AudioDelivery(0);
    for (int packet = 0; packet < 200; packet++)
    {
        if (!silent)
        {
            for (int i = 0; i < 480; i++)
            {
                pcm[2*i] = packet < 100 ? (float)(0.5 * Math.Sin(2 * Math.PI * 1000 * i / rate)) : 0;
                pcm[2*i+1] = packet >= 100 ? (float)(0.25 * Math.Sin(2 * Math.PI * 1500 * i / rate)) : 0;
            }
        }
        var bytes = MemoryMarshal.AsBytes(pcm.AsSpan());
        delivery.Record(bytes.Length, packet * 10);
        observation.Push(bytes, 32);
    }
    Require(observation.Done.Task.IsCompletedSuccessfully && delivery.Count == 200, "200 callbacks, 96000 frames");
    var result = JsonSerializer.SerializeToElement(observation.Encode(DateTimeOffset.UnixEpoch, true)).GetProperty("content");
    var levels = JsonDocument.Parse(result[0].GetProperty("text").GetString()!).RootElement.GetProperty("peak_dBFS");
    byte[] wav = Convert.FromBase64String(result[1].GetProperty("data").GetString()!);
    Require(wav.Length == 384044 && BitConverter.ToInt16(wav, 22) == 2 && BitConverter.ToInt32(wav, 24) == rate &&
        BitConverter.ToInt32(wav,40) == 384000, "PCM16 stereo WAV structure");
    var samples = MemoryMarshal.Cast<byte,short>(wav.AsSpan(44));
    int[] peaks = new int[4];
    for (int i = 0; i < samples.Length; i++)
    {
        int index = 2 * (i / (2 * rate)) + i % 2;
        peaks[index] = Math.Max(peaks[index], Math.Abs((int)samples[i]));
    }
    if (silent)
    {
        Require(peaks.All(p => p == 0) && levels.EnumerateArray().All(p=>p.ValueKind == JsonValueKind.Null), "zero PCM and null dBFS");
        for (int t = 2000; t <= 15000; t += 10) delivery.Record(3840, t);
        Require(delivery.Remaining(15001) == 4999 && delivery.Count == 1501, "15 seconds of silent delivery");
    }
    else
        Require(peaks.SequenceEqual(new[] {16384,0,0,8192}) && levels[0].GetDouble() == -6.02 &&
            levels[1].GetDouble() == -12.04, "left 1 kHz then right 1.5 kHz, no channel bleed");
}
