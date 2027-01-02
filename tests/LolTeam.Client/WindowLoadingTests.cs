// Loads the real windows and views without a screen, to catch XAML and binding mistakes that the compiler cannot see.
using System;
using System.Collections.Generic;
using System.Threading;
using Avalonia;
using Avalonia.Skia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LolTeam.Client.Services;
using LolTeam.Client.Tests.Support;
using LolTeam.Client.Views;
using Xunit;

namespace LolTeam.Client.Tests
{

    [Collection("Headless Avalonia")]
    public sealed class WindowLoadingTests
    {

        private static readonly object Gate=new object();
        private static bool Started;

        private static void SetHeadlessStarted()
        {

            lock(Gate)
            {

                if(Started)
                    return;

                AppBuilder.Configure<App>().UseSkia().UseHarfBuzz().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing=false }).SetupWithoutStarting();
                Started=true;

            }

        }// Starts Avalonia once for all the tests, with a fake screen.

        internal static T GetOnUiThread<T>(Func<T> Work)
        {

            SetHeadlessStarted();

            return Dispatcher.UIThread.Invoke(Work);

        }// Runs code on the UI thread, as Avalonia requires.

        private static List<Control> GetAllControls(Control Root)
        {

            List<Control> Found=new List<Control>();

            Found.Add(Root);

            List<Visual> Descendants=new List<Visual>(Root.GetVisualDescendants());

            for(int Index=0; Index<Descendants.Count; Index++)
            {

                if(Descendants[Index] is Control Item)
                    Found.Add(Item);

            }

            return Found;

        }// The control and everything inside it.

        [Fact]
        public void MainWindowShowsSettingsWithItsTextsAndTheHeader()
        {

            using TemporaryFolder Folder=new TemporaryFolder();

            List<string> Texts=GetOnUiThread(()=>
            {

                AppServices Services=AppServices.Create(Folder.GetFile("settings.json"), Folder.GetFile("data.db"));
                MainWindow Window=new MainWindow { DataContext=Services.MainWindow };

                Window.Show();
                Dispatcher.UIThread.RunJobs();

                List<string> Found=new List<string>();
                List<Control> Controls=GetAllControls(Window);

                for(int Index=0; Index<Controls.Count; Index++)
                {

                    if(Controls[Index] is TextBlock Block && Block.Text is not null)
                        Found.Add(Block.Text);

                    if(Controls[Index] is Button Button && Button.Content is string Label)
                        Found.Add(Label);

                }

                Window.Close();

                return Found;

            });

            Assert.Contains("Team of Legends", Texts);
            Assert.Contains("Paramètres", Texts);
            Assert.Contains("Menu", Texts);
            Assert.Contains("Langue de l'interface", Texts);
            Assert.Contains("Enregistrer", Texts);

        }// Title, header buttons and the settings form are really on the screen.

        [Fact]
        public void ChoosingAMenuEntryChangesTheScreenAndTheLanguageChangesTheTexts()
        {

            using TemporaryFolder Folder=new TemporaryFolder();

            List<string> Texts=GetOnUiThread(()=>
            {

                AppServices Services=AppServices.Create(Folder.GetFile("settings.json"), Folder.GetFile("data.db"));
                MainWindow Window=new MainWindow { DataContext=Services.MainWindow };

                Window.Show();
                Services.MainWindow.Menu.Items[5].OpenCommand.Execute(null);
                Services.Localizer.SetLanguage("en");
                Dispatcher.UIThread.RunJobs();

                List<string> Found=new List<string>();
                List<Control> Controls=GetAllControls(Window);

                for(int Index=0; Index<Controls.Count; Index++)
                {

                    if(Controls[Index] is TextBlock Block && Block.Text is not null)
                        Found.Add(Block.Text);

                }

                Window.Close();

                return Found;

            });

            Assert.Contains("Contact", Texts);
            Assert.Contains("Coming soon", Texts);
            Assert.DoesNotContain("Langue de l'interface", Texts);

        }// The placeholder screen replaced the settings, in English.

    }

}
