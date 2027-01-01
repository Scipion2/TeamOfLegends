// Tests of the filters of the statistics screens.
using System;
using System.Collections.Generic;
using LolTeam.Client.Services;
using LolTeam.Client.ViewModels;
using LolTeam.Contracts.Enums;
using LolTeam.Stats.Filters;
using Xunit;

namespace LolTeam.Client.Tests
{

    public sealed class StatsFilterTests
    {

        private readonly Localizer Localizer=new Localizer();
        private readonly StatsFilterViewModel Filter;

        public StatsFilterTests()
        {

            Filter=new StatsFilterViewModel(Localizer, TimeZoneInfo.Utc);

        }// A filter in UTC, so that dates are predictable.

        [Fact]
        public void NothingChosenMeansNoRestriction()
        {

            StatsFilter Result=Filter.GetFilter();

            Assert.Null(Result.From);
            Assert.Null(Result.To);
            Assert.Null(Result.QueueKinds);
            Assert.Null(Result.Positions);
            Assert.Null(Result.Puuids);
            Assert.Null(Result.ChampionNames);
            Assert.Equal(SubstituteDisplay.All, Result.SubstituteDisplay);
            Assert.False(Result.IncludeRemakes);

        }// Everything is counted by default.

        [Fact]
        public void BothDaysAreIncludedFromFirstToLastSecond()
        {

            Filter.FromDate=new DateTime(2027, 3, 10, 15, 30, 0);
            Filter.ToDate=new DateTime(2027, 3, 12, 8, 0, 0);

            StatsFilter Result=Filter.GetFilter();

            Assert.Equal(new DateTimeOffset(2027, 3, 10, 0, 0, 0, TimeSpan.Zero), Result.From);
            Assert.Equal(new DateTimeOffset(2027, 3, 12, 23, 59, 59, TimeSpan.Zero), Result.To);

        }// Start of the first day, end of the last day, whatever the time typed.

        [Fact]
        public void DaysUseTheOffsetOfTheTimeZone()
        {

            TimeZoneInfo Paris=TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris");
            StatsFilterViewModel Local=new StatsFilterViewModel(Localizer, Paris);

            Local.FromDate=new DateTime(2027, 7, 1);
            Local.ToDate=new DateTime(2027, 7, 1);

            Assert.Equal(new DateTimeOffset(2027, 7, 1, 0, 0, 0, TimeSpan.FromHours(2)), Local.GetFilter().From);
            Assert.Equal(new DateTimeOffset(2027, 7, 1, 23, 59, 59, TimeSpan.FromHours(2)), Local.GetFilter().To);

        }// Summer time in Paris: +02:00.

        [Fact]
        public void UncheckedQueuesAndPositionsBecomeSets()
        {

            Filter.Queues[0].IsSelected=false;
            Filter.Positions[1].IsSelected=false;

            StatsFilter Result=Filter.GetFilter();

            Assert.NotNull(Result.QueueKinds);
            Assert.DoesNotContain(QueueKind.SoloQueue, Result.QueueKinds);
            Assert.Contains(QueueKind.Flex, Result.QueueKinds);
            Assert.NotNull(Result.Positions);
            Assert.DoesNotContain(GamePosition.Jungle, Result.Positions);
            Assert.Equal(4, Result.Positions.Count);

        }// Only what is unchecked is left out.

        [Fact]
        public void PlayersAreSortedByTheCallerAndKeepTheirChoice()
        {

            Filter.SetPlayers(new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("p1", "Anna#EUW"), new KeyValuePair<string, string>("p2", "Bob#EUW") });
            Filter.Players[1].IsSelected=false;

            Assert.Equal(new HashSet<string> { "p1" }, Filter.GetFilter().Puuids);

            Filter.SetPlayers(new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("p1", "Anna#EUW"), new KeyValuePair<string, string>("p2", "Bob#EUW"), new KeyValuePair<string, string>("p3", "Cy#EUW") });

            Assert.False(Filter.Players[1].IsSelected);
            Assert.True(Filter.Players[2].IsSelected);
            Assert.Equal(new HashSet<string> { "p1", "p3" }, Filter.GetFilter().Puuids);

        }// A new player appears checked; a player already unchecked stays unchecked.

        [Fact]
        public void ChampionListIsSortedDeduplicatedAndKeepsTheChoice()
        {

            Filter.SetChampions(new List<string> { "Zed", "Ahri", "Zed", "" });

            Assert.Equal(new List<string> { "Tous les champions", "Ahri", "Zed" }, Filter.ChampionChoices);

            Filter.SelectedChampionIndex=2;

            Assert.Equal(new HashSet<string> { "Zed" }, Filter.GetFilter().ChampionNames);

            Filter.SetChampions(new List<string> { "Ahri", "Garen", "Zed" });

            Assert.Equal(3, Filter.SelectedChampionIndex);
            Assert.Equal(new HashSet<string> { "Zed" }, Filter.GetFilter().ChampionNames);

            Filter.SetChampions(new List<string> { "Ahri" });

            Assert.Equal(0, Filter.SelectedChampionIndex);
            Assert.Null(Filter.GetFilter().ChampionNames);

        }// The chosen champion stays chosen when still present, otherwise back to all.

        [Fact]
        public void ControlSendingMinusOneDoesNotLoseTheChoice()
        {

            Filter.SetChampions(new List<string> { "Ahri", "Zed" });
            Filter.SelectedChampionIndex=1;
            Filter.SelectedChampionIndex=-1;
            Filter.SelectedSubstituteIndex=2;
            Filter.SelectedSubstituteIndex=-1;

            Assert.Equal(1, Filter.SelectedChampionIndex);
            Assert.Equal(SubstituteDisplay.SubstitutesOnly, Filter.GetFilter().SubstituteDisplay);

        }// A list that is rebuilt makes the control report "nothing selected"; this is ignored.

        [Fact]
        public void ApplyIsRefusedWhenThePeriodEndsBeforeItStarts()
        {

            int Applied=0;

            Filter.Applied+=(Sender, Arguments)=>Applied++;
            Filter.FromDate=new DateTime(2027, 3, 12);
            Filter.ToDate=new DateTime(2027, 3, 10);

            Filter.ApplyCommand.Execute(null);

            Assert.Equal(0, Applied);
            Assert.False(Filter.GetIsPeriodValid());
            Assert.Equal("La date de début doit être avant la date de fin.", Filter.Status);

            Filter.ToDate=new DateTime(2027, 3, 12);
            Filter.ApplyCommand.Execute(null);

            Assert.Equal(1, Applied);
            Assert.Equal(string.Empty, Filter.Status);

        }// Same day for both is a valid one-day period.

        [Fact]
        public void ResetPutsEverythingBackAndApplies()
        {

            int Applied=0;

            Filter.Applied+=(Sender, Arguments)=>Applied++;
            Filter.SetPlayers(new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("p1", "Anna#EUW") });
            Filter.SetChampions(new List<string> { "Ahri" });
            Filter.FromDate=new DateTime(2027, 3, 1);
            Filter.Queues[2].IsSelected=false;
            Filter.Players[0].IsSelected=false;
            Filter.SelectedChampionIndex=1;
            Filter.SelectedSubstituteIndex=1;
            Filter.IncludeRemakes=true;

            Filter.ResetCommand.Execute(null);

            StatsFilter Result=Filter.GetFilter();

            Assert.Equal(1, Applied);
            Assert.Null(Result.From);
            Assert.Null(Result.QueueKinds);
            Assert.Null(Result.Puuids);
            Assert.Null(Result.ChampionNames);
            Assert.Equal(SubstituteDisplay.All, Result.SubstituteDisplay);
            Assert.False(Result.IncludeRemakes);

        }// Back to "everything".

        [Fact]
        public void TextsFollowTheLanguage()
        {

            Localizer.SetLanguage("en");

            Assert.Equal("Filters", Filter.Title);
            Assert.False(string.IsNullOrEmpty(Filter.Queues[0].Label));
            Assert.Equal("All champions", Filter.ChampionChoices[0]);
            Assert.Equal("Starters only", Filter.SubstituteChoices[1]);
            Assert.Equal("Support", Filter.Positions[4].Label);

        }// English on the fly.

    }

}
