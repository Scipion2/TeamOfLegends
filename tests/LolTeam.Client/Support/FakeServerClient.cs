// A server that lives in memory: the tests decide what it answers and can see what was asked.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using LolTeam.Client.Services.Server;
using LolTeam.Contracts.Enums;
using LolTeam.Contracts.Riot;
using LolTeam.Contracts.Teams;

namespace LolTeam.Client.Tests.Support
{

    internal sealed class FakeServerClient : IServerClient
    {

        // Identifiers per "puuid|queueId"; paging is applied like the real server does.
        public Dictionary<string, List<string>> Identifiers { get; }=new Dictionary<string, List<string>>();

        public Dictionary<string, string> MatchJson { get; }=new Dictionary<string, string>();

        public Dictionary<string, ResolveRiotIdResponse> Accounts { get; }=new Dictionary<string, ResolveRiotIdResponse>();

        public List<MatchIdsQuery> Queries { get; }=new List<MatchIdsQuery>();

        public List<string> Downloads { get; }=new List<string>();

        public List<string> Calls { get; }=new List<string>();

        // Ranks per puuid; a player who is not listed is unranked.
        public Dictionary<string, SoloRankResponse> Ranks { get; }=new Dictionary<string, SoloRankResponse>();

        // Failures per puuid for the rank request.
        public Dictionary<string, Exception> RankFailures { get; }=new Dictionary<string, Exception>();

        public List<string> RankCalls { get; }=new List<string>();

        public TeamDto? Team { get; set; }

        public bool SignedIn { get; set; }

        public Exception? SignInFailure { get; set; }

        public Exception? MatchFailure { get; set; }

        public Exception? IdsFailure { get; set; }

        public Exception? TeamFailure { get; set; }

        public bool IsSignedIn
        {

            get
            {

                return SignedIn;

            }

        }// Set by the tests.

        public Task SetSignedInAsync(string Login, string Password, CancellationToken CancelToken)
        {

            Calls.Add("signin:"+Login+":"+Password);

            if(SignInFailure is not null)
                throw SignInFailure;

            SignedIn=true;

            return Task.CompletedTask;

        }// Records the call.

        public Task SetRegisteredAsync(string Login, string Password, CancellationToken CancelToken)
        {

            Calls.Add("register:"+Login+":"+Password);

            if(SignInFailure is not null)
                throw SignInFailure;

            SignedIn=true;

            return Task.CompletedTask;

        }// Records the call.

        public Task SetSignedOutAsync(CancellationToken CancelToken)
        {

            Calls.Add("signout");
            SignedIn=false;

            return Task.CompletedTask;

        }// Records the call.

        public Task<ResolveRiotIdResponse> GetAccountAsync(string GameName, string TagLine, PlatformRoute Platform, CancellationToken CancelToken)
        {

            Calls.Add("account:"+GameName+"#"+TagLine+":"+Platform);

            if(Accounts.TryGetValue(GameName+"#"+TagLine, out ResolveRiotIdResponse? Found))
                return Task.FromResult(Found);

            throw new ApiConnector.Errors.ApiException("not found", System.Net.HttpStatusCode.NotFound, "{\"code\":\"notFound\",\"message\":\"Riot ID not found\"}", null, false);

        }// Known accounts only.

        public Task<SoloRankResponse> GetSoloRankAsync(string Puuid, PlatformRoute Platform, CancellationToken CancelToken)
        {

            RankCalls.Add(Puuid);

            if(RankFailures.TryGetValue(Puuid, out Exception? Failure))
                throw Failure;

            return Task.FromResult(Ranks.TryGetValue(Puuid, out SoloRankResponse? Found) ? Found : new SoloRankResponse(RankTier.Unranked, 0, 0));

        }// The configured rank, or unranked.

        public Task<IReadOnlyList<string>> GetMatchIdsAsync(MatchIdsQuery Query, CancellationToken CancelToken)
        {

            Queries.Add(Query);

            if(IdsFailure is not null)
                throw IdsFailure;

            string Key=Query.Puuid+"|"+(Query.QueueId?.ToString(System.Globalization.CultureInfo.InvariantCulture)??"all");
            List<string> All=Identifiers.TryGetValue(Key, out List<string>? Found) ? Found : new List<string>();
            List<string> Page=new List<string>();

            for(int Index=Query.StartIndex; Index<All.Count && Page.Count<Query.Count; Index++)
                Page.Add(All[Index]);

            return Task.FromResult<IReadOnlyList<string>>(Page);

        }// One page of the configured list.

        public Task<string> GetMatchJsonAsync(string MatchId, CancellationToken CancelToken)
        {

            Downloads.Add(MatchId);

            if(MatchFailure is not null)
                throw MatchFailure;

            return Task.FromResult(MatchJson[MatchId]);

        }// The configured JSON.

        public Task<TeamDto?> GetTeamAsync(CancellationToken CancelToken)
        {

            if(TeamFailure is not null)
                throw TeamFailure;

            return Task.FromResult(Team);

        }// The configured team.

        public Task<TeamDto> SetTeamCreatedAsync(string Name, CancellationToken CancelToken)
        {

            Calls.Add("createteam:"+Name);
            Team=new TeamDto("T1", Name, DateTimeOffset.UnixEpoch, null, new List<TeamMemberDto>(), new VacationStateDto(false, null, null, 0, null), null);

            return Task.FromResult(Team);

        }// Creates an empty team.

        public Task<TeamDto> SetSlotAsync(string TeamId, SetSlotRequest Request, CancellationToken CancelToken)
        {

            Calls.Add("setslot:"+TeamId+":"+Request.Kind+":"+Request.Index+":"+Request.GameName+"#"+Request.TagLine+":"+Request.Puuid);

            List<TeamMemberDto> Members=new List<TeamMemberDto>(Team!.Members);

            Members.RemoveAll(Member=>Member.Slot is not null && Member.Slot.Kind==Request.Kind && Member.Slot.Index==Request.Index);
            Members.Add(new TeamMemberDto(Request.Puuid, Request.GameName, Request.TagLine, new SlotDto(Request.Kind, Request.Index), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, false));
            Team=Team with { Members=Members };

            return Task.FromResult(Team);

        }// Puts the member in the slot.

        public Task<TeamDto> SetSlotClearedAsync(string TeamId, ClearSlotRequest Request, CancellationToken CancelToken)
        {

            Calls.Add("clearslot:"+TeamId+":"+Request.Kind+":"+Request.Index);

            List<TeamMemberDto> Members=new List<TeamMemberDto>();

            for(int Index=0; Index<Team!.Members.Count; Index++)
            {

                TeamMemberDto Member=Team.Members[Index];

                Members.Add(Member.Slot is not null && Member.Slot.Kind==Request.Kind && Member.Slot.Index==Request.Index ? Member with { Slot=null } : Member);

            }

            Team=Team with { Members=Members };

            return Task.FromResult(Team);

        }// Keeps the member but removes the place.

    }

}
