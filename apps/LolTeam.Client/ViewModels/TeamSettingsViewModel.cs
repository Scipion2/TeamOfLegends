// Team screen: sign in to the server, create the team, and fill its ten places with Riot IDs.
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using ApiConnector.Errors;
using LolTeam.Client.Services;
using LolTeam.Client.Services.Server;
using LolTeam.Contracts.Enums;
using LolTeam.Contracts.Riot;
using LolTeam.Contracts.Teams;

namespace LolTeam.Client.ViewModels
{

    public sealed class TeamSettingsViewModel : ViewModelBase
    {

        // Places of a team: 5 players, 2 substitutes, 1 coach, 2 co-coaches.
        private static readonly (SlotKind Kind, int Count)[] SlotPlan={ (SlotKind.Player, 5), (SlotKind.Substitute, 2), (SlotKind.Coach, 1), (SlotKind.CoCoach, 2) };

        private readonly IServerClient Server;
        private readonly ISettingsStore Store;
        private readonly ILocalizer Localizer;
        private string AddressText;
        private string LoginText=string.Empty;
        private string PasswordText=string.Empty;
        private string NewTeamNameText=string.Empty;
        private string StatusMessage=string.Empty;
        private bool SignedIn;
        private TeamDto? CurrentTeam;

        public TeamSettingsViewModel(IServerClient Server, ISettingsStore Store, ILocalizer Localizer)
        {

            this.Server=Server;
            this.Store=Store;
            this.Localizer=Localizer;

            AddressText=Store.GetSettings().ServerAddress;
            SignedIn=Server.IsSignedIn;

            List<TeamSlotViewModel> Created=new List<TeamSlotViewModel>();

            for(int PlanIndex=0; PlanIndex<SlotPlan.Length; PlanIndex++)
            {

                for(int Index=0; Index<SlotPlan[PlanIndex].Count; Index++)
                    Created.Add(new TeamSlotViewModel(SlotPlan[PlanIndex].Kind, Index, Localizer, GetSlotSetAsync, GetSlotClearedAsync));

            }

            Slots=Created;
            SignInCommand=new AsyncRelayCommand(CancelToken=>GetSignedInAsync(false, CancelToken));
            RegisterCommand=new AsyncRelayCommand(CancelToken=>GetSignedInAsync(true, CancelToken));
            SignOutCommand=new AsyncRelayCommand(GetSignedOutAsync);
            CreateTeamCommand=new AsyncRelayCommand(GetTeamCreatedAsync);
            Localizer.LanguageChanged+=(Sender, Arguments)=>SetTextsRefreshed();

        }// Reads the saved server address and prepares the ten places.

        public event EventHandler? SignedInChanged;// Raised after a sign-in or a sign-out, so that the collection can start or stop.

        public IReadOnlyList<TeamSlotViewModel> Slots { get; }

        public ICommand SignInCommand { get; }

        public ICommand RegisterCommand { get; }

        public ICommand SignOutCommand { get; }

        public ICommand CreateTeamCommand { get; }

        public string ServerAddress
        {

            get
            {

                return AddressText;

            }

            set
            {

                SetField(ref AddressText, value);

            }

        }// Address of the server.

        public string Login
        {

            get
            {

                return LoginText;

            }

            set
            {

                SetField(ref LoginText, value);

            }

        }// Account login.

        public string Password
        {

            get
            {

                return PasswordText;

            }

            set
            {

                SetField(ref PasswordText, value);

            }

        }// Account password; emptied after a successful sign-in, never saved.

        public string NewTeamName
        {

            get
            {

                return NewTeamNameText;

            }

            set
            {

                SetField(ref NewTeamNameText, value);

            }

        }// Name typed for a team to create.

        public string Status
        {

            get
            {

                return StatusMessage;

            }

            private set
            {

                SetField(ref StatusMessage, value);

            }

        }// Result of the last action, for the user.

        public bool IsSignedIn
        {

            get
            {

                return SignedIn;

            }

        }// True while signed in.

        public bool IsSignedOut
        {

            get
            {

                return !SignedIn;

            }

        }// The opposite, for the screen.

        public bool HasTeam
        {

            get
            {

                return CurrentTeam is not null;

            }

        }// True when the signed-in user has a team.

        public bool HasNoTeam
        {

            get
            {

                return SignedIn && CurrentTeam is null;

            }

        }// True when signed in without a team: the screen offers to create one.

        public string TeamTitle
        {

            get
            {

                return CurrentTeam is null ? string.Empty : Localizer.GetText("Team.TeamLoaded", CurrentTeam.Name);

            }

        }// "Team: name".

        public string Title
        {

            get
            {

                return Localizer.GetText("Team.Title");

            }

        }// Title of the screen.

        public string ServerAddressLabel
        {

            get
            {

                return Localizer.GetText("Team.ServerAddress");

            }

        }// Label of the address field.

        public string LoginLabel
        {

            get
            {

                return Localizer.GetText("Team.Login");

            }

        }// Label of the login field.

        public string PasswordLabel
        {

            get
            {

                return Localizer.GetText("Team.Password");

            }

        }// Label of the password field.

        public string SignInLabel
        {

            get
            {

                return Localizer.GetText("Team.SignIn");

            }

        }// Label of the sign-in button.

        public string RegisterLabel
        {

            get
            {

                return Localizer.GetText("Team.Register");

            }

        }// Label of the register button.

        public string SignOutLabel
        {

            get
            {

                return Localizer.GetText("Team.SignOut");

            }

        }// Label of the sign-out button.

        public string NoTeamText
        {

            get
            {

                return Localizer.GetText("Team.NoTeam");

            }

        }// "You do not have a team yet."

        public string TeamNameLabel
        {

            get
            {

                return Localizer.GetText("Team.TeamName");

            }

        }// Label of the team name field.

        public string CreateTeamLabel
        {

            get
            {

                return Localizer.GetText("Team.CreateTeam");

            }

        }// Label of the create button.

        public string RiotIdLabel
        {

            get
            {

                return Localizer.GetText("Team.RiotId");

            }

        }// Label of the Riot ID fields.

        public static bool GetIsRiotId(string Text, out string GameName, out string TagLine)
        {

            GameName=string.Empty;
            TagLine=string.Empty;

            int Hash=Text.LastIndexOf('#');

            if(Hash<=0 || Hash==Text.Length-1)
                return false;

            GameName=Text.Substring(0, Hash).Trim();
            TagLine=Text.Substring(Hash+1).Trim();

            return GameName.Length>0 && TagLine.Length>0;

        }// True for "Name#TAG" (both parts filled); the name may contain spaces, the split is at the last #.

        private string GetErrorText(Exception Failure)
        {

            if(Failure is ApiException Api)
            {

                return Api.StatusCode is null
                    ? Localizer.GetText("Team.NetworkError", Api.Message)
                    : Localizer.GetText("Team.Error", ServerClient.GetErrorMessage(Api));

            }

            return Localizer.GetText("Team.Error", Failure.Message);

        }// Message for a failed request.

        private async Task GetSignedInAsync(bool IsRegistration, CancellationToken CancelToken)
        {

            string Address=AddressText.Trim();

            if(Address.Length==0)
            {

                Status=Localizer.GetText("Team.AddressRequired");

                return;

            }

            if(!ServerClient.GetIsValidAddress(Address))
            {

                Status=Localizer.GetText("Team.AddressInvalid");

                return;

            }

            if(string.IsNullOrWhiteSpace(LoginText) || PasswordText.Length==0)
            {

                Status=Localizer.GetText("Team.CredentialsRequired");

                return;

            }

            // The address is saved first: the server client reads it from the settings at each request.
            Store.SetSettings(Store.GetSettings() with { ServerAddress=Address });

            try
            {

                if(IsRegistration)
                    await Server.SetRegisteredAsync(LoginText.Trim(), PasswordText, CancelToken);
                else
                    await Server.SetSignedInAsync(LoginText.Trim(), PasswordText, CancelToken);

                PasswordText=string.Empty;
                RaisePropertyChanged(nameof(Password));
                SetSignedState(true);
                Status=Localizer.GetText("Team.SignedIn");

                await GetTeamLoadedAsync(CancelToken);

            }
            catch(Exception Failure) when(Failure is ApiException or InvalidOperationException or HttpRequestException)
            {

                Status=GetErrorText(Failure);

            }

        }// Signs in (or registers), then loads the team.

        private async Task GetSignedOutAsync(CancellationToken CancelToken)
        {

            await Server.SetSignedOutAsync(CancelToken);

            CurrentTeam=null;
            SetSignedState(false);
            SetTeamDisplayed(null);
            Status=string.Empty;

        }// Signs out and clears the team display.

        private async Task GetTeamLoadedAsync(CancellationToken CancelToken)
        {

            SetTeamDisplayed(await Server.GetTeamAsync(CancelToken));

        }// Reads the team of the user.

        private async Task GetTeamCreatedAsync(CancellationToken CancelToken)
        {

            if(string.IsNullOrWhiteSpace(NewTeamNameText))
                return;

            try
            {

                SetTeamDisplayed(await Server.SetTeamCreatedAsync(NewTeamNameText.Trim(), CancelToken));
                Status=string.Empty;

            }
            catch(Exception Failure) when(Failure is ApiException or InvalidOperationException or HttpRequestException)
            {

                Status=GetErrorText(Failure);

            }

        }// Creates the team.

        private async Task GetSlotSetAsync(TeamSlotViewModel Slot, CancellationToken CancelToken)
        {

            if(CurrentTeam is null)
                return;

            if(!GetIsRiotId(Slot.RiotId, out string GameName, out string TagLine))
            {

                Slot.Status=Localizer.GetText("Team.RiotIdInvalid");

                return;

            }

            try
            {

                ResolveRiotIdResponse Account=await Server.GetAccountAsync(GameName, TagLine, Store.GetSettings().Region, CancelToken);

                SetTeamDisplayed(await Server.SetSlotAsync(CurrentTeam.Id, new SetSlotRequest(Account.Puuid, Account.GameName, Account.TagLine, Slot.Kind, Slot.Index), CancelToken));

                Slot.RiotId=string.Empty;
                Slot.Status=Localizer.GetText("Team.SlotSaved");

            }
            catch(Exception Failure) when(Failure is ApiException or InvalidOperationException or HttpRequestException)
            {

                Slot.Status=GetErrorText(Failure);

            }

        }// Finds the PUUID of the typed Riot ID and puts the player in the place.

        private async Task GetSlotClearedAsync(TeamSlotViewModel Slot, CancellationToken CancelToken)
        {

            if(CurrentTeam is null)
                return;

            try
            {

                SetTeamDisplayed(await Server.SetSlotClearedAsync(CurrentTeam.Id, new ClearSlotRequest(Slot.Kind, Slot.Index), CancelToken));

                Slot.Status=Localizer.GetText("Team.SlotCleared");

            }
            catch(Exception Failure) when(Failure is ApiException or InvalidOperationException or HttpRequestException)
            {

                Slot.Status=GetErrorText(Failure);

            }

        }// Empties the place.

        private void SetSignedState(bool Value)
        {

            SignedIn=Value;
            RaisePropertyChanged(nameof(IsSignedIn));
            RaisePropertyChanged(nameof(IsSignedOut));
            RaisePropertyChanged(nameof(HasNoTeam));
            SignedInChanged?.Invoke(this, EventArgs.Empty);

        }// Updates the sign-in state and tells the listeners.

        public string GetTeamName()
        {

            return CurrentTeam is null ? string.Empty : CurrentTeam.Name;

        }// Name of the loaded team, or an empty text when no team is loaded (used in the header of the PDF export).

        public IReadOnlyDictionary<string, string> GetMemberNames()
        {

            Dictionary<string, string> Names=new Dictionary<string, string>();

            for(int Index=0; CurrentTeam is not null && Index<CurrentTeam.Members.Count; Index++)
                Names[CurrentTeam.Members[Index].Puuid]=CurrentTeam.Members[Index].GameName+"#"+CurrentTeam.Members[Index].TagLine;

            return Names;

        }// Riot ID of each member of the loaded team, by identifier (empty when signed out).

        private void SetTeamDisplayed(TeamDto? Team)
        {

            CurrentTeam=Team;

            for(int Index=0; Index<Slots.Count; Index++)
            {

                TeamMemberDto? Holder=null;

                for(int MemberIndex=0; Team is not null && MemberIndex<Team.Members.Count; MemberIndex++)
                {

                    SlotDto? Slot=Team.Members[MemberIndex].Slot;

                    if(Slot is not null && Slot.Kind==Slots[Index].Kind && Slot.Index==Slots[Index].Index)
                        Holder=Team.Members[MemberIndex];

                }

                Slots[Index].SetHolder(Holder?.GameName, Holder?.TagLine);

            }

            RaisePropertyChanged(nameof(HasTeam));
            RaisePropertyChanged(nameof(HasNoTeam));
            RaisePropertyChanged(nameof(TeamTitle));

        }// Shows a team (or none) and who holds each place.

        private void SetTextsRefreshed()
        {

            RaisePropertyChanged(nameof(Title));
            RaisePropertyChanged(nameof(ServerAddressLabel));
            RaisePropertyChanged(nameof(LoginLabel));
            RaisePropertyChanged(nameof(PasswordLabel));
            RaisePropertyChanged(nameof(SignInLabel));
            RaisePropertyChanged(nameof(RegisterLabel));
            RaisePropertyChanged(nameof(SignOutLabel));
            RaisePropertyChanged(nameof(NoTeamText));
            RaisePropertyChanged(nameof(TeamNameLabel));
            RaisePropertyChanged(nameof(CreateTeamLabel));
            RaisePropertyChanged(nameof(RiotIdLabel));
            RaisePropertyChanged(nameof(TeamTitle));

        }// Refreshes every text after a language change.

    }

}
