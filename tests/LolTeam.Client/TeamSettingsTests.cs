// Tests of the team screen: sign-in, team creation and the ten places.
using System;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using ApiConnector.Errors;
using LolTeam.Client.Services;
using LolTeam.Client.Tests.Support;
using LolTeam.Client.ViewModels;
using LolTeam.Contracts.Enums;
using LolTeam.Contracts.Riot;
using Xunit;

namespace LolTeam.Client.Tests
{

    public sealed class TeamSettingsTests
    {

        private readonly Localizer Localizer=new Localizer();
        private readonly FakeSettingsStore Store=new FakeSettingsStore();
        private readonly FakeServerClient Server=new FakeServerClient();
        private readonly TeamSettingsViewModel Screen;

        public TeamSettingsTests()
        {

            Store.Current=Store.Current with { ServerAddress="https://srv.example", Region=PlatformRoute.Euw1 };
            Screen=new TeamSettingsViewModel(Server, Store, Localizer);

        }// A screen on the fakes, not signed in.

        private async Task SetSignedInAsync()
        {

            Screen.Login="alice";
            Screen.Password="Secret-Password-1";// allow-secret: dummy password used by the tests only

            await ((AsyncRelayCommand)Screen.SignInCommand).RunAsync();

        }// Fills the form and signs in.

        [Fact]
        public void ScreenStartsSignedOutWithTheSavedAddressAndTenPlaces()
        {

            Assert.Equal("https://srv.example", Screen.ServerAddress);
            Assert.True(Screen.IsSignedOut);
            Assert.False(Screen.HasTeam);
            Assert.Equal(10, Screen.Slots.Count);
            Assert.Equal("Joueur 1", Screen.Slots[0].Label);
            Assert.Equal("Remplaçant 2", Screen.Slots[6].Label);
            Assert.Equal("Coach", Screen.Slots[7].Label);
            Assert.Equal("Co-coach 2", Screen.Slots[9].Label);

        }// 5 players, 2 substitutes, 1 coach, 2 co-coaches.

        [Theory]
        [InlineData("", "alice", "pw", "Indiquez l'adresse du serveur.")]
        [InlineData("srv.example", "alice", "pw", "Adresse du serveur invalide : elle doit commencer par http:// ou https://.")]
        [InlineData("https://srv.example", "", "pw", "Identifiant et mot de passe requis.")]
        [InlineData("https://srv.example", "alice", "", "Identifiant et mot de passe requis.")]
        public async Task InvalidFormIsRefusedBeforeAnyCall(string Address, string Login, string Password, string Expected)
        {

            Screen.ServerAddress=Address;
            Screen.Login=Login;
            Screen.Password=Password;

            await ((AsyncRelayCommand)Screen.SignInCommand).RunAsync();

            Assert.Equal(Expected, Screen.Status);
            Assert.Empty(Server.Calls);

        }// Checked locally first.

        [Fact]
        public async Task SignInSavesTheAddressForgetsThePasswordAndLoadsTheTeam()
        {

            Server.Team=MatchData.GetTeam();

            int Notifications=0;

            Screen.SignedInChanged+=(Sender, Arguments)=>Notifications++;
            Screen.ServerAddress="  https://other.example  ";

            await SetSignedInAsync();

            Assert.True(Screen.IsSignedIn);
            Assert.False(Screen.IsSignedOut);
            Assert.Equal("https://other.example", Store.Current.ServerAddress);
            Assert.Equal(string.Empty, Screen.Password);
            Assert.Contains("signin:alice:Secret-Password-1", Server.Calls);
            Assert.True(Screen.HasTeam);
            Assert.Equal("Équipe : Team", Screen.TeamTitle);
            Assert.Equal(1, Notifications);

        }// The password is never kept after use.

        [Fact]
        public async Task RegisterUsesTheRegistrationCall()
        {

            Screen.Login="alice";
            Screen.Password="Secret-Password-1";// allow-secret: dummy password used by the tests only

            await ((AsyncRelayCommand)Screen.RegisterCommand).RunAsync();

            Assert.Contains("register:alice:Secret-Password-1", Server.Calls);
            Assert.True(Screen.IsSignedIn);

        }// Same form, other button.

        [Fact]
        public async Task RefusedSignInShowsTheServerMessageAndKeepsThePassword()
        {

            Server.SignInFailure=new ApiException("401", HttpStatusCode.Unauthorized, "{\"code\":\"invalidCredentials\",\"message\":\"Wrong login or password\"}", null, false);

            await SetSignedInAsync();

            Assert.False(Screen.IsSignedIn);
            Assert.Equal("Erreur du serveur : Wrong login or password", Screen.Status);
            Assert.Equal("Secret-Password-1", Screen.Password);

        }// The user can correct a typo without retyping everything.

        [Fact]
        public async Task UnreachableServerIsExplained()
        {

            Server.SignInFailure=new ApiException("Connection refused", null, null, null, true);

            await SetSignedInAsync();

            Assert.Equal("Serveur injoignable : Connection refused", Screen.Status);

        }// No status code means no answer.

        [Fact]
        public async Task SignedInWithoutTeamOffersToCreateOne()
        {

            await SetSignedInAsync();

            Assert.True(Screen.HasNoTeam);
            Assert.False(Screen.HasTeam);

            Screen.NewTeamName="  My Team  ";

            await ((AsyncRelayCommand)Screen.CreateTeamCommand).RunAsync();

            Assert.Contains("createteam:My Team", Server.Calls);
            Assert.True(Screen.HasTeam);
            Assert.False(Screen.HasNoTeam);

        }// The name is trimmed.

        [Fact]
        public async Task EmptyTeamNameCreatesNothing()
        {

            await SetSignedInAsync();

            Screen.NewTeamName="   ";

            await ((AsyncRelayCommand)Screen.CreateTeamCommand).RunAsync();

            Assert.DoesNotContain(Server.Calls, Call=>Call.StartsWith("createteam", StringComparison.Ordinal));

        }// Nothing to send.

        [Fact]
        public async Task PlacesShowWhoHoldsThem()
        {

            Server.Team=MatchData.GetTeam();

            await SetSignedInAsync();

            Assert.Equal("Player1#EUW", Screen.Slots[0].Holder);
            Assert.Equal("Sub#EUW", Screen.Slots[5].Holder);
            Assert.Equal("(vide)", Screen.Slots[6].Holder);
            Assert.Equal("Coach#EUW", Screen.Slots[7].Holder);

        }// Read from the team of the server.

        [Fact]
        public async Task MemberNamesListEveryMemberOfTheLoadedTeam()
        {

            Assert.Empty(Screen.GetMemberNames());

            Server.Team=MatchData.GetTeam();

            await SetSignedInAsync();

            IReadOnlyDictionary<string, string> Names=Screen.GetMemberNames();

            Assert.Equal("Player1#EUW", Names["p1"]);
            Assert.Equal("Sub#EUW", Names["s1"]);
            Assert.Equal(7, Names.Count);

        }// Used by the statistics screens to show Riot IDs instead of identifiers.

        [Fact]
        public async Task TypingARiotIdAndConfirmingPutsThePlayerInThePlace()
        {

            Server.Team=MatchData.GetTeam();
            Server.Accounts["New Guy#EUW"]=new ResolveRiotIdResponse("puuid-new", "New Guy", "EUW");

            await SetSignedInAsync();

            TeamSlotViewModel Slot=Screen.Slots[6];

            Slot.RiotId="New Guy#EUW";

            await ((AsyncRelayCommand)Slot.SetCommand).RunAsync();

            Assert.Contains("account:New Guy#EUW:Euw1", Server.Calls);
            Assert.Contains("setslot:T1:Substitute:1:New Guy#EUW:puuid-new", Server.Calls);
            Assert.Equal("New Guy#EUW", Slot.Holder);
            Assert.Equal(string.Empty, Slot.RiotId);
            Assert.Equal("Enregistré.", Slot.Status);

        }// The region comes from the settings.

        [Theory]
        [InlineData("")]
        [InlineData("NoTag")]
        [InlineData("#TAG")]
        [InlineData("Name#")]
        public async Task BadRiotIdIsRefusedLocally(string Typed)
        {

            Server.Team=MatchData.GetTeam();

            await SetSignedInAsync();
            Screen.Slots[6].RiotId=Typed;

            await ((AsyncRelayCommand)Screen.Slots[6].SetCommand).RunAsync();

            Assert.Equal("Riot ID invalide : écrivez Nom#TAG.", Screen.Slots[6].Status);
            Assert.DoesNotContain(Server.Calls, Call=>Call.StartsWith("account", StringComparison.Ordinal));

        }// Checked before the server is bothered.

        [Fact]
        public async Task UnknownRiotIdShowsTheServerMessageInThePlace()
        {

            Server.Team=MatchData.GetTeam();

            await SetSignedInAsync();
            Screen.Slots[6].RiotId="Ghost#EUW";

            await ((AsyncRelayCommand)Screen.Slots[6].SetCommand).RunAsync();

            Assert.Equal("Erreur du serveur : Riot ID not found", Screen.Slots[6].Status);
            Assert.Equal("(vide)", Screen.Slots[6].Holder);
            Assert.Equal("Ghost#EUW", Screen.Slots[6].RiotId);

        }// The typed text is kept for correction.

        [Fact]
        public async Task ClearingAPlaceEmptiesIt()
        {

            Server.Team=MatchData.GetTeam();

            await SetSignedInAsync();
            await ((AsyncRelayCommand)Screen.Slots[0].ClearCommand).RunAsync();

            Assert.Contains("clearslot:T1:Player:0", Server.Calls);
            Assert.Equal("(vide)", Screen.Slots[0].Holder);
            Assert.Equal("Place vidée.", Screen.Slots[0].Status);

        }// The member stays in the team without a place (server rule).

        [Fact]
        public async Task SignOutClearsTheTeamAndTheState()
        {

            Server.Team=MatchData.GetTeam();

            await SetSignedInAsync();

            int Notifications=0;

            Screen.SignedInChanged+=(Sender, Arguments)=>Notifications++;

            await ((AsyncRelayCommand)Screen.SignOutCommand).RunAsync();

            Assert.True(Screen.IsSignedOut);
            Assert.False(Screen.HasTeam);
            Assert.Equal("(vide)", Screen.Slots[0].Holder);
            Assert.Equal(1, Notifications);

        }// Back to the connection form.

        [Fact]
        public async Task TeamTextsFollowTheLanguage()
        {

            Server.Team=MatchData.GetTeam();

            await SetSignedInAsync();

            Localizer.SetLanguage("en");

            Assert.Equal("Team", Screen.Title);
            Assert.Equal("Team: Team", Screen.TeamTitle);
            Assert.Equal("Player 1", Screen.Slots[0].Label);
            Assert.Equal("Clear", Screen.Slots[0].ClearLabel);

        }// English on the fly.

        [Theory]
        [InlineData("Name#EUW", true, "Name", "EUW")]
        [InlineData("Some Name#1234", true, "Some Name", "1234")]
        [InlineData("  Spaced  # TAG ", true, "Spaced", "TAG")]
        [InlineData("a#b#TAG", true, "a#b", "TAG")]
        [InlineData("NoHash", false, "", "")]
        [InlineData("#TAG", false, "", "")]
        [InlineData("Name#", false, "", "")]
        [InlineData("   #   ", false, "", "")]
        public void RiotIdIsSplitAtTheLastHash(string Text, bool Expected, string ExpectedName, string ExpectedTag)
        {

            Assert.Equal(Expected, TeamSettingsViewModel.GetIsRiotId(Text, out string Name, out string Tag));
            Assert.Equal(ExpectedName, Name);
            Assert.Equal(ExpectedTag, Tag);

        }// Name#TAG parsing.

    }

}
