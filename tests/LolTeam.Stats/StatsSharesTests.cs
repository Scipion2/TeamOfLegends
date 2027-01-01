// Tests of the distributions used by the pie charts.
using System.Collections.Generic;
using LolTeam.Stats.Aggregation;
using LolTeam.Stats.Filters;
using LolTeam.Stats.Model;
using LolTeam.Stats.Tests.Support;
using Xunit;

namespace LolTeam.Stats.Tests
{

    public sealed class StatsSharesTests
    {

        private readonly StatsShares Shares=new StatsShares();

        private static List<PlayerGameLine> GetLines(params string[] ChampionNames)
        {

            List<PlayerGameLine> Lines=new List<PlayerGameLine>();

            for(int Index=0; Index<ChampionNames.Length; Index++)
                Lines.Add(LineData.GetLine() with { MatchId="M"+Index, ChampionName=ChampionNames[Index] });

            return Lines;

        }// One line per name, each in its own game.

        [Fact]
        public void EntriesAreSortedByGamesThenByKey()
        {

            IReadOnlyList<ShareSlice> Slices=Shares.GetSharesByChampion(GetLines("Zed", "Ahri", "Ahri", "Lux"), new StatsFilter(), 6);

            Assert.Equal(3, Slices.Count);
            Assert.Equal("Ahri", Slices[0].Key);
            Assert.Equal(2, Slices[0].Games);
            Assert.Equal("Lux", Slices[1].Key);
            Assert.Equal("Zed", Slices[2].Key);

        }// Lux and Zed have one game each: alphabetical order.

        [Fact]
        public void SmallEntriesAreGatheredInAnOthersSlice()
        {

            IReadOnlyList<ShareSlice> Slices=Shares.GetSharesByChampion(GetLines("A", "A", "A", "B", "B", "C", "D", "E"), new StatsFilter(), 3);

            Assert.Equal(3, Slices.Count);
            Assert.Equal("A", Slices[0].Key);
            Assert.Equal("B", Slices[1].Key);
            Assert.True(Slices[2].IsOthers);
            Assert.Equal(3, Slices[2].Games);
            Assert.Equal(string.Empty, Slices[2].Key);

        }// C, D and E: one game each.

        [Fact]
        public void ExactlyTheMaximumGivesNoOthersSlice()
        {

            IReadOnlyList<ShareSlice> Slices=Shares.GetSharesByChampion(GetLines("A", "B", "C"), new StatsFilter(), 3);

            Assert.Equal(3, Slices.Count);
            Assert.DoesNotContain(Slices, Slice=>Slice.IsOthers);

        }// Nothing to gather.

        [Fact]
        public void PlayersAreCountedByPuuid()
        {

            List<PlayerGameLine> Lines=new List<PlayerGameLine>
            {

                LineData.GetLine() with { MatchId="M1", Puuid="p1" },
                LineData.GetLine() with { MatchId="M2", Puuid="p2" },
                LineData.GetLine() with { MatchId="M3", Puuid="p2" },

            };

            IReadOnlyList<ShareSlice> Slices=Shares.GetSharesByPlayer(Lines, new StatsFilter(), 6);

            Assert.Equal("p2", Slices[0].Key);
            Assert.Equal(2, Slices[0].Games);
            Assert.Equal("p1", Slices[1].Key);

        }// p2 played twice.

        [Fact]
        public void TheFilterIsApplied()
        {

            List<PlayerGameLine> Lines=GetLines("A", "B");
            StatsFilter Filter=new StatsFilter { ChampionNames=new HashSet<string> { "B" } };

            IReadOnlyList<ShareSlice> Slices=Shares.GetSharesByChampion(Lines, Filter, 6);

            Assert.Single(Slices);
            Assert.Equal("B", Slices[0].Key);

        }// Only champion B is kept.

    }

}
