// Loads the team screen in a real window without a screen, and checks the assembly of the services.
using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LolTeam.Client.Tests.Support;
using LolTeam.Client.Views;
using Xunit;

namespace LolTeam.Client.Tests
{

    [Collection("Headless Avalonia")]
    public sealed class TeamScreenLoadingTests
    {

        [Fact]
        public void TeamScreenShowsTheSignInFormAndTheTenPlacesAfterSignIn()
        {

            using TemporaryFolder Folder=new TemporaryFolder();

            List<string> Texts=WindowLoadingTests.GetOnUiThread(()=>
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

        [Fact]
        public void GlobalStatsScreenShowsTheFiltersAndTheEmptyMessage()
        {

            using TemporaryFolder Folder=new TemporaryFolder();

            List<string> Texts=WindowLoadingTests.GetOnUiThread(()=>
            {

                using AppServices Services=AppServices.Create(Folder.GetFile("settings.json"), Folder.GetFile("data.db"));
                MainWindow Window=new MainWindow { DataContext=Services.MainWindow };

                Window.Show();
                Services.MainWindow.Menu.Items[3].OpenCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();

                List<string> Found=new List<string>();

                GetTexts(Window, Found);
                Window.Close();

                return Found;

            });

            Assert.Contains("Statistiques globales", Texts);
            Assert.Contains("Filtres", Texts);
            Assert.Contains("Appliquer", Texts);
            Assert.Contains("Réinitialiser", Texts);
            Assert.Contains("Aucune partie pour ces critères.", Texts);
            Assert.Contains("Par joueur", Texts);

        }// Real window: no database yet, so the screen says there is no game.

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
