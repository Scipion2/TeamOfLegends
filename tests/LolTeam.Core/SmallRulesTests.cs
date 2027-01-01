// Tests of the collection policy, the region routing and the position mapping.
using System;
using LolTeam.Contracts.Enums;
using LolTeam.Core.Games;
using LolTeam.Core.Riot;
using Xunit;

namespace LolTeam.Core.Tests
{

    public sealed class SmallRulesTests
    {

        [Fact]
        public void BacklogStartsOneYearBeforeTheTeamCreation()
        {

            Assert.Equal(new DateTimeOffset(2026, 3, 10, 0, 0, 0, TimeSpan.Zero), CollectionPolicy.GetBacklogStart(new DateTimeOffset(2027, 3, 10, 0, 0, 0, TimeSpan.Zero)));
            Assert.Equal(new DateTimeOffset(2027, 2, 28, 0, 0, 0, TimeSpan.Zero), CollectionPolicy.GetBacklogStart(new DateTimeOffset(2028, 2, 29, 0, 0, 0, TimeSpan.Zero)));

        }// Including the leap day.

        [Fact]
        public void RetentionGoesBackTheGivenNumberOfYears()
        {

            Assert.Equal(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero), CollectionPolicy.GetRetentionStart(new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero), 2));
            Assert.Throws<ArgumentOutOfRangeException>(()=>CollectionPolicy.GetRetentionStart(DateTimeOffset.UnixEpoch, 0));

        }// At least one year.

        [Fact]
        public void OpponentRanksAreWantedForGamesLessThanSevenDaysOld()
        {

            DateTimeOffset Now=new DateTimeOffset(2027, 1, 10, 12, 0, 0, TimeSpan.Zero);

            Assert.True(CollectionPolicy.GetIsOpponentRankWanted(Now.AddDays(-6).AddHours(-23), Now));
            Assert.False(CollectionPolicy.GetIsOpponentRankWanted(Now.AddDays(-7), Now));
            Assert.False(CollectionPolicy.GetIsOpponentRankWanted(Now.AddDays(-30), Now));
            Assert.True(CollectionPolicy.GetIsOpponentRankWanted(Now, Now));

        }// Exactly seven days old is already too old.

        [Theory]
        [InlineData(PlatformRoute.Euw1, RegionalRoute.Europe)]
        [InlineData(PlatformRoute.Me1, RegionalRoute.Europe)]
        [InlineData(PlatformRoute.Na1, RegionalRoute.Americas)]
        [InlineData(PlatformRoute.La2, RegionalRoute.Americas)]
        [InlineData(PlatformRoute.Kr, RegionalRoute.Asia)]
        [InlineData(PlatformRoute.Oc1, RegionalRoute.Sea)]
        [InlineData(PlatformRoute.Sg2, RegionalRoute.Sea)]
        public void PlatformMapsToItsRegionalRoute(PlatformRoute Platform, RegionalRoute Expected)
        {

            Assert.Equal(Expected, RegionRouting.GetRegionalRoute(Platform));

        }// Examples of each region.

        [Fact]
        public void EveryPlatformHasARegionalRoute()
        {

            PlatformRoute[] All=Enum.GetValues<PlatformRoute>();

            for(int Index=0; Index<All.Length; Index++)
                RegionRouting.GetRegionalRoute(All[Index]);

            Assert.Throws<ArgumentOutOfRangeException>(()=>RegionRouting.GetRegionalRoute((PlatformRoute)999));

        }// A new platform added to the enumeration cannot be forgotten.

        [Theory]
        [InlineData("TOP", GamePosition.Top)]
        [InlineData("jungle", GamePosition.Jungle)]
        [InlineData("MIDDLE", GamePosition.Middle)]
        [InlineData("BOTTOM", GamePosition.Bottom)]
        [InlineData("UTILITY", GamePosition.Utility)]
        [InlineData("", GamePosition.Unknown)]
        [InlineData("Invalid", GamePosition.Unknown)]
        public void PositionTextIsConverted(string Text, GamePosition Expected)
        {

            Assert.Equal(Expected, PositionMapping.GetPosition(Text));

        }// Riot sends upper case, and an empty text when it does not know.

    }

}
