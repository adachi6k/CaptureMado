using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("CaptureMado")]
[assembly: AssemblyProduct("CaptureMado")]

internal static class PortableLauncher
{
    [STAThread]
    private static int Main(string[] args)
    {
        string runtime = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Runtime");
        // The monitor accepts only these standalone switches.
        string[] switches = Array.FindAll(args, a =>
            a == "--play" || a == "--720" || a == "--1080" || a == "--verify" ||
            a == "--check-ai" || a == "--check-compat" || a == "--check-audio" || a == "--audio-live" || a == "--fps-only" || a == "--verify-audio" || a == "--verify-recovery" || a == "--observe-resume");
        try
        {
            using (Process.Start(new ProcessStartInfo {
                FileName = Path.Combine(runtime, "CaptureMado.exe"),
                WorkingDirectory = runtime,
                Arguments = string.Join(" ", switches),
                UseShellExecute = false
            })) { }
            return 0;
        }
        catch (System.ComponentModel.Win32Exception error)
        {
            string hint = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja"
                ? "起動できません。ZIP 全体を展開し、Runtime フォルダーを元の位置に置いてください。"
                : "Cannot start CaptureMado. Extract the entire ZIP and keep the Runtime folder in place.";
            MessageBox.Show(hint + Environment.NewLine + error.Message, "CaptureMado",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
}
