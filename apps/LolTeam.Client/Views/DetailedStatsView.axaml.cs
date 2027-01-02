// Code behind of the detailed statistics screen: only the export button (the window-related part of the PDF export).
using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LolTeam.Client.ViewModels;

namespace LolTeam.Client.Views
{

    public partial class DetailedStatsView : UserControl
    {

        public DetailedStatsView()
        {

            InitializeComponent();

        }// Loads the XAML.

        private async void OnExportClick(object? Sender, RoutedEventArgs Arguments)
        {

            if(DataContext is IPdfExportable Source)
                await PdfExportAction.SetExportedAsync(this, Results, Source);

        }// The export button: the picture of the results goes to the PDF.

    }

}
