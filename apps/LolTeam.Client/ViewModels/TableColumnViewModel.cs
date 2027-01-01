// A column header of a statistics table: its title, a sort arrow and the command that sorts by it.
using System;
using System.Windows.Input;

namespace LolTeam.Client.ViewModels
{

    public sealed class TableColumnViewModel
    {

        public TableColumnViewModel(string Id, string Label, string Arrow, double Width, ICommand SortCommand)
        {

            this.Id=Id;
            this.Label=Label;
            this.Arrow=Arrow;
            this.Width=Width;
            this.SortCommand=SortCommand;

        }// Identifier (statistic id or "name"), title, arrow, width and sort command.

        public string Id { get; }

        public string Label { get; }

        public string Arrow { get; }// Empty, or an arrow when the table is sorted by this column.

        public double Width { get; }

        public ICommand SortCommand { get; }

        public string Header
        {

            get
            {

                return Arrow.Length==0 ? Label : Label+" "+Arrow;

            }

        }// Title followed by the arrow.

    }

}
