// Starts the application: builds the services by hand, then shows the main window.
using System;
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

                Desktop.MainWindow=new MainWindow { DataContext=Services.MainWindow };

            }

            base.OnFrameworkInitializationCompleted();

        }// Creates the main window once Avalonia is ready.

    }

}
