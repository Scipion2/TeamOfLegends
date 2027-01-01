// A row of a statistics table: a name and one text per column.
using System;
using System.Collections.Generic;

namespace LolTeam.Client.ViewModels
{

    public sealed class TableRowViewModel
    {

        public TableRowViewModel(string Name, IReadOnlyList<string> Cells)
        {

            this.Name=Name;
            this.Cells=Cells;

        }// The name (first column) and the texts of the other columns.

        public string Name { get; }

        public IReadOnlyList<string> Cells { get; }

    }

}
