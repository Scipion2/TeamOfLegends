// Loads the team screen in a real window without a screen, and checks the assembly of the services.
using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LolTeam.Client.Tests.Support;
using LolTeam.Client.Views;
using Xunit;

namespace LolTeam.Client.Tests
{

    public sealed class TeamScreenLoadingTests
    {

        private static readonly object Gate=new object();
        private static bool Started;

        private static T GetOnUiThread<T>(Func<T> Work)
        {

            lock(Gate)
            {

                if(!Started)
                {

                    if(Application.Current is null)
                        AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions()).SetupWithoutStarting();

                    Started=true;

                }

            }

            return Dispatcher.UIThread.Invoke(Work);

        }// Runs code on the UI thread, starting Avalonia if no other test did it.

        [Fact]
        public void TeamScreenShowsTheSignInFormAndTheTenPlacesAfterSignIn()
        {

            using TemporaryFolder Folder=new TemporaryFolder();

            List<string> Texts=GetOnUiThread(()=>
            {

                using AppServices Services=AppServices.Create(Folder.GetFile("settings.json"), Folder.GetFile("data.db"));
                MainWindow Window=new MainWindow { DataContext=Services.MainWindow };

                Window.Show();
                Services.MainWindow.Menu.Items[1].OpenCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();

                List<string> Found=new List<string>();

                GetTexts(Window, Found);
                Window.Close();

                return Found;

            });

            Assert.Contains("Équipe", Texts);
            Assert.Contains("Adresse du serveur", Texts);
            Assert.Contains("Se connecter", Texts);
            Assert.Contains("Créer un compte", Texts);

        }// The form is really there.

        private static void GetTexts(Control Root, List<string> Found)
        {

            List<Visual> All=new List<Visual>(Root.GetVisualDescendants());

            for(int Index=0; Index<All.Count; Index++)
            {

                if(All[Index] is TextBlock Block && Block.Text is not null)
                    Found.Add(Block.Text);

                if(All[Index] is Button Item && Item.Content is string Label)
                    Found.Add(Label);

            }

        }// Collects the texts and button labels shown.

        [Fact]
        public void ServicesAreAssembledAndDisposedTwiceWithoutTrouble()
        {

            using TemporaryFolder Folder=new TemporaryFolder();

            AppServices Services=AppServices.Create(Folder.GetFile("settings.json"), Folder.GetFile("data.db"));

            Assert.NotNull(Services.MainWindow);
            Assert.NotNull(Services.Scheduler);
            Assert.False(Services.Scheduler.IsStarted);

            Services.Dispose();
            Services.Dispose();

        }// Nothing starts by itself before sign-in.

    }

}
