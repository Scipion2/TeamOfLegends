// Wraps a fake server and makes the team request wait, so a test can start a second run while the first one is busy.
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

    internal sealed class BlockingServer : IServerClient
    {

        private readonly FakeServerClient Inner;
        private readonly Task Gate;

        public BlockingServer(FakeServerClient Inner, Task Gate)
        {

            this.Inner=Inner;
            this.Gate=Gate;

        }// The real fake, and the task that lets the first run continue.

        public TaskCompletionSource Entered { get; }=new TaskCompletionSource();

        public bool IsSignedIn
        {

            get
            {

                return Inner.IsSignedIn;

            }

        }// As the inner server.

        public async Task<TeamDto?> GetTeamAsync(CancellationToken CancelToken)
        {

            Entered.SetResult();
            await Gate;

            return await Inner.GetTeamAsync(CancelToken);

        }// Waits for the gate, then answers.

        public Task SetSignedInAsync(string Login, string Password, CancellationToken CancelToken)
        {

            return Inner.SetSignedInAsync(Login, Password, CancelToken);

        }// Passed on.

        public Task SetRegisteredAsync(string Login, string Password, CancellationToken CancelToken)
        {

            return Inner.SetRegisteredAsync(Login, Password, CancelToken);

        }// Passed on.

        public Task SetSignedOutAsync(CancellationToken CancelToken)
        {

            return Inner.SetSignedOutAsync(CancelToken);

        }// Passed on.

        public Task<ResolveRiotIdResponse> GetAccountAsync(string GameName, string TagLine, PlatformRoute Platform, CancellationToken CancelToken)
        {

            return Inner.GetAccountAsync(GameName, TagLine, Platform, CancelToken);

        }// Passed on.

        public Task<SoloRankResponse> GetSoloRankAsync(string Puuid, PlatformRoute Platform, CancellationToken CancelToken)
        {

            return Inner.GetSoloRankAsync(Puuid, Platform, CancelToken);

        }// Passed on.

        public Task<IReadOnlyList<string>> GetMatchIdsAsync(MatchIdsQuery Query, CancellationToken CancelToken)
        {

            return Inner.GetMatchIdsAsync(Query, CancelToken);

        }// Passed on.

        public Task<string> GetMatchJsonAsync(string MatchId, CancellationToken CancelToken)
        {

            return Inner.GetMatchJsonAsync(MatchId, CancelToken);

        }// Passed on.

        public Task<TeamDto> SetTeamCreatedAsync(string Name, CancellationToken CancelToken)
        {

            return Inner.SetTeamCreatedAsync(Name, CancelToken);

        }// Passed on.

        public Task<TeamDto> SetSlotAsync(string TeamId, SetSlotRequest Request, CancellationToken CancelToken)
        {

            return Inner.SetSlotAsync(TeamId, Request, CancelToken);

        }// Passed on.

        public Task<TeamDto> SetSlotClearedAsync(string TeamId, ClearSlotRequest Request, CancellationToken CancelToken)
        {

            return Inner.SetSlotClearedAsync(TeamId, Request, CancelToken);

        }// Passed on.

    }

}
