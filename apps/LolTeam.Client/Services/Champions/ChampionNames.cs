// Reads the champion name tables embedded in the application (one file per language) and answers the display name of a champion.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace LolTeam.Client.Services.Champions
{

    public sealed class ChampionNames : IChampionNames
    {

        private static readonly JsonSerializerOptions JsonOptions=new JsonSerializerOptions { PropertyNameCaseInsensitive=true };
        private static readonly ChampionNameTable EmptyTable=new ChampionNameTable(string.Empty, new Dictionary<string, string>());

        private readonly ILocalizer Localizer;
        private readonly Dictionary<string, ChampionNameTable> Tables=new Dictionary<string, ChampionNameTable>();

        public ChampionNames(ILocalizer Localizer)
        {

            this.Localizer=Localizer;

        }// The language is read from the localizer each time, so a language change is followed without any event.

        public string GetDisplayName(string ChampionName)
        {

            ChampionNameTable Table=GetTable(Localizer.Language);
            string? DisplayName;

            return Table.Names.TryGetValue(ChampionName, out DisplayName) ? DisplayName : ChampionName;

        }// The listed display name, or the internal name when the champion is not an exception (or is new).

        private ChampionNameTable GetTable(string Language)
        {

            ChampionNameTable? Table;

            if(Tables.TryGetValue(Language, out Table))
                return Table;

            Table=GetTableRead(Language);
            Tables[Language]=Table;

            return Table;

        }// The table of a language, read from the resources the first time only.

        private static ChampionNameTable GetTableRead(string Language)
        {

            using Stream? Input=typeof(ChampionNames).Assembly.GetManifestResourceStream("ChampionNames."+Language+".json");

            if(Input is null)
                return EmptyTable;

            return JsonSerializer.Deserialize<ChampionNameTable>(Input, JsonOptions)??EmptyTable;

        }// Reads one embedded file; a missing language gives an empty table (internal names are then shown).

    }

}
