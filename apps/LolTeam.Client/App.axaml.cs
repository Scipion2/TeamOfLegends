// Starts the application: builds the services by hand, then shows the main window.
using System;
using System.Threading;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using LolTeam.Client.Views;

namespace LolTeam.Client
{

    public sealed class App : Application
    {

        public override void Initialize()
        {

            AvaloniaXamlLoader.Load(this);

        }// Loads App.axaml.

        public override void OnFrameworkInitializationCompleted()
        {

            if(ApplicationLifetime is IClassicDesktopStyleApplicationLifetime Desktop)
            {

                AppServices Services=AppServices.Create();

                MainWindow Window=new MainWindow { DataContext=Services.MainWindow };

                // The update check starts once the window is visible, so it never delays the start.
                Window.Opened+=async (Sender, Arguments)=>await Services.RunStartupAsync(CancellationToken.None);
                Desktop.MainWindow=Window;
                Desktop.Exit+=(Sender, Arguments)=>Services.Dispose();

            }

            base.OnFrameworkInitializationCompleted();

        }// Creates the main window once Avalonia is ready.

    }

}
