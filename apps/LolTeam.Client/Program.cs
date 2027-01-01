// Entry point of the desktop application.
using System;
using Avalonia;

namespace LolTeam.Client
{

    public static class Program
    {

        [STAThread]
        public static void Main(string[] Arguments)
        {

            BuildAvaloniaApp().StartWithClassicDesktopLifetime(Arguments);

        }// Starts the application and blocks until the main window is closed.

        public static AppBuilder BuildAvaloniaApp()
        {

            return AppBuilder.Configure<App>().UsePlatformDetect();

        }// Configures Avalonia for the current operating system.

    }

}
