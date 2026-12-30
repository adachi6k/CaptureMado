using Microsoft.UI.Xaml;
using System;
using System.IO;
namespace CaptureMado;

public partial class App : Application
{
    Window? main;
    public App()
    {
        InitializeComponent();
        UnhandledException += (_, e) => File.WriteAllText(Path.Combine(Path.GetTempPath(), "CaptureMado-error.txt"), e.Exception.ToString());
    }
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        main = new MainWindow(); main.Activate();
    }
}
