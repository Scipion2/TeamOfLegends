// Tests of the predefined statistics list.
using System;
using System.Collections.Generic;
using LolTeam.Stats.Aggregation;
using LolTeam.Stats.Catalog;
using LolTeam.Stats.Filters;
using LolTeam.Stats.Tests.Support;
using Xunit;

namespace LolTeam.Stats.Tests
{

    public sealed class StatCatalogTests
    {

        [Fact]
        public void IdsAndLabelKeysAreUniqueAndFilled()
        {

            IReadOnlyList<StatDefinition> All=StatCatalog.GetAll();
            HashSet<string> Ids=new HashSet<string>();
            HashSet<string> Labels=new HashSet<string>();

            for(int Index=0; Index<All.Count; Index++)
            {

                Assert.False(string.IsNullOrWhiteSpace(All[Index].Id));
                Assert.StartsWith("Stat.", All[Index].LabelKey, StringComparison.Ordinal);
                Assert.True(Ids.Add(All[Index].Id));
                Assert.True(Labels.Add(All[Index].LabelKey));

            }

            Assert.True(All.Count>=10);

        }// The client translates the label keys; a duplicate would show the same text twice.

        [Fact]
        public void ValuesAreReadFromTheAggregate()
        {

            AggregateStats Stats=new StatsAggregator().GetAggregate(LineData.GetSampleLines(), new StatsFilter());

            Assert.Equal(3.0, StatCatalog.GetById("games")!.GetValue(Stats), 6);
            Assert.Equal(2.0/3.0, StatCatalog.GetById("winRate")!.GetValue(Stats), 6);
            Assert.Equal(4.25, StatCatalog.GetById("kda")!.GetValue(Stats), 6);
            Assert.Equal(StatFormat.Percentage, StatCatalog.GetById("winRate")!.Format);

        }// The catalog reads the same numbers as the aggregate.

        [Fact]
        public void UnknownIdGivesNull()
        {

            Assert.Null(StatCatalog.GetById("doesNotExist"));

        }// No exception.

    }

}
