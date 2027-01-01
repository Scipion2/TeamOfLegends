// Tests of the header: the Refresh button and the collection message.
using System;
using System.Threading.Tasks;
using LolTeam.Client.Services;
using LolTeam.Client.Services.Collection;
using LolTeam.Client.Tests.Support;
using LolTeam.Client.ViewModels;
using Xunit;

namespace LolTeam.Client.Tests
{

    public sealed class HeaderTests
    {

        private readonly Localizer Localizer=new Localizer();
        private readonly FakeServerClient Server=new FakeServerClient();
        private readonly FakeCollectionService Collection=new FakeCollectionService();
        private readonly HeaderViewModel Header;

        public HeaderTests()
        {

            Header=new HeaderViewModel(Localizer, new NavigationService(), ()=>{ }, Collection, Server);

        }// A header on the fakes.

        [Fact]
        public void RefreshNeedsASignIn()
        {

            Assert.False(Header.RefreshCommand.CanExecute(null));

            Server.SignedIn=true;

            Assert.True(Header.RefreshCommand.CanExecute(null));

        }// No collection without a server.

        [Fact]
        public async Task RefreshRunsTheCollection()
        {

            Server.SignedIn=true;

            await ((AsyncRelayCommand)Header.RefreshCommand).RunAsync();

            Assert.Equal(1, Collection.RunCount);

        }// Manual refresh.

        [Fact]
        public void SignInStateChangeIsAnnouncedToTheButton()
        {

            int Notifications=0;

            Header.RefreshCommand.CanExecuteChanged+=(Sender, Arguments)=>Notifications++;
            Header.SetRefreshStateRefreshed();

            Assert.Equal(1, Notifications);

        }// The screen asks again whether the button is available.

        [Theory]
        [InlineData(CollectionState.Idle, 0, null, "")]
        [InlineData(CollectionState.Running, 12, null, "Collecte en cours… 12 nouvelles parties")]
        [InlineData(CollectionState.Completed, 3, null, "Collecte terminée : 3 nouvelles parties")]
        [InlineData(CollectionState.Failed, 0, "boom", "Échec de la collecte : boom")]
        [InlineData(CollectionState.Cancelled, 0, null, "Collecte annulée")]
        [InlineData(CollectionState.NotSignedIn, 0, null, "Connexion au serveur requise")]
        [InlineData(CollectionState.NoTeam, 0, null, "Aucune équipe : créez-la dans l'écran Équipe")]
        public void CollectionMessageFollowsTheStatus(CollectionState State, long Count, string? Detail, string Expected)
        {

            Collection.SetStatusRaised(new CollectionStatus(State, Count, Detail));

            Assert.Equal(Expected, Header.CollectionText);

        }// One message per state.

        [Fact]
        public void StatusChangeNotifiesTheScreen()
        {

            int Notifications=0;

            Header.PropertyChanged+=(Sender, Arguments)=>
            {

                if(Arguments.PropertyName=="CollectionText")
                    Notifications++;

            };

            Collection.SetStatusRaised(new CollectionStatus(CollectionState.Running, 1, null));

            Assert.Equal(1, Notifications);

        }// The message is read again.

        [Fact]
        public void MessageAndLabelFollowTheLanguage()
        {

            Collection.SetStatusRaised(new CollectionStatus(CollectionState.Completed, 2, null));
            Localizer.SetLanguage("en");

            Assert.Equal("Collection finished: 2 new games", Header.CollectionText);
            Assert.Equal("Refresh", Header.RefreshText);

        }// English on the fly.

    }

}
