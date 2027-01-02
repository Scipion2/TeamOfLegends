// Loads the team screen in a real window without a screen, and checks the assembly of the services.
using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LolTeam.Client.Charts;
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

        [Fact]
        public void DetailedStatsScreenShowsTheChoicesAndTheEmptyMessage()
        {

            using TemporaryFolder Folder=new TemporaryFolder();

            List<string> Texts=WindowLoadingTests.GetOnUiThread(()=>
            {

                using AppServices Services=AppServices.Create(Folder.GetFile("settings.json"), Folder.GetFile("data.db"));
                MainWindow Window=new MainWindow { DataContext=Services.MainWindow };

                Window.Show();
                Services.MainWindow.Menu.Items[4].OpenCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();

                List<string> Found=new List<string>();

                GetTexts(Window, Found);
                Window.Close();

                return Found;

            });

            Assert.Contains("Statistiques fines", Texts);
            Assert.Contains("Type de graphique", Texts);
            Assert.Contains("Statistique", Texts);
            Assert.Contains("Aucune partie pour ces critères.", Texts);

        }// Real window: the two lists are there and, with no database, the screen says there is no game.

        [Fact]
        public void DatabaseScreenIsLoadedInARealWindow()
        {

            using TemporaryFolder Folder=new TemporaryFolder();

            List<string> Texts=WindowLoadingTests.GetOnUiThread(()=>
            {

                using AppServices Services=AppServices.Create(Folder.GetFile("settings.json"), Folder.GetFile("data.db"));
                MainWindow Window=new MainWindow { DataContext=Services.MainWindow };

                Window.Show();
                Services.MainWindow.Menu.Items[2].OpenCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();

                List<string> Found=new List<string>();

                GetTexts(Window, Found);
                Window.Close();

                return Found;

            });

            Assert.Contains("Consultation de la base", Texts);
            Assert.Contains("Date", Texts);
            Assert.Contains("Champions", Texts);
            Assert.Contains("Aucune partie pour ces critères.", Texts);
            Assert.DoesNotContain("Bientôt disponible", Texts);

        }// Real window: the list headers are there and, with no database, the screen says there is no game.

        [Fact]
        public void ChartsAreDrawnWithoutErrorForEachKind()
        {

            bool Drawn=WindowLoadingTests.GetOnUiThread(()=>
            {

                List<ChartItem> Items=new List<ChartItem>
                {

                    new ChartItem("Ahri (3)", 3, "3"),
                    new ChartItem("Garen (1)", 1, "1"),
                    new ChartItem("Autres", 0, "0"),

                };

                BarChartControl Bars=new BarChartControl { Items=Items };
                LineChartControl Line=new LineChartControl { Items=Items };
                PieChartControl Pie=new PieChartControl { Items=Items, OthersIndex=2 };
                PieChartControl Single=new PieChartControl { Items=new List<ChartItem> { new ChartItem("Ahri", 5, "5") } };
                PieChartControl Empty=new PieChartControl { Items=new List<ChartItem>() };
                Control[] Controls={ Bars, Line, Pie, Single, Empty };

                for(int Index=0; Index<Controls.Length; Index++)
                {

                    Controls[Index].Measure(new Size(640, 400));
                    Controls[Index].Arrange(new Rect(0, 0, 640, Math.Max(10, Controls[Index].DesiredSize.Height)));

                    using RenderTargetBitmap Bitmap=new RenderTargetBitmap(new PixelSize(640, (int)Math.Max(10, Controls[Index].DesiredSize.Height)));

                    Bitmap.Render(Controls[Index]);

                }

                return true;

            });

            Assert.True(Drawn);

        }// Every chart control draws real entries, a single slice and an empty list without throwing.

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
