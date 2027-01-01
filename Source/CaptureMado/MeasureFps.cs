using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace CaptureMado;

public sealed partial class MainWindow
{
    // No screenshots, audio samples, hold or full-screen transitions during this test.
    async Task MeasureFps()
    {
        string path = Path.Combine(VerificationDirectory(), "fps.txt");
        File.WriteAllText(path, "CaptureMado frame reader and presentation rates\n");
        void Note(string message) => File.AppendAllText(path, message + Environment.NewLine);
        try
        {
            if (Camera.SelectedIndex < 0) { Note("No default USB Video device"); return; }
            int index = formats.FindIndex(f => f.VideoFormat.Width == 1280 && f.VideoFormat.Height == 720 &&
                Rate(f) > 59 && f.Subtype == "NV12");
            if (index < 0) { Note("720p60 NV12 unavailable"); return; }
            Format.SelectedIndex = index;
            await Run();
            var current = reader;
            if (current == null) { Note("Reader unavailable"); return; }
            Note(mode);
            await Task.Delay(2000);
            for (int i = 0; i < 5; i++)
            {
                if (closed || current != reader || paused) { Note("Interrupted"); return; }
                int events = Volatile.Read(ref received), draws = shown;
                long start = Stopwatch.GetTimestamp();
                await Task.Delay(3000);
                double seconds = Stopwatch.GetElapsedTime(start).TotalSeconds;
                if (closed || current != reader || paused) { Note("Interrupted"); return; }
                int count = Volatile.Read(ref received) - events;
                Note(FormattableString.Invariant($"seconds={seconds:F3} callbacks={count} presents={shown-draws} callbackHz={count/seconds:F2} presentHz={(shown-draws)/seconds:F2}"));
            }
        }
        finally { if (!closed) Close(); }
    }
}
