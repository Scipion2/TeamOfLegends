// Everything the client asks of the Team of Legends server.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using LolTeam.Contracts.Enums;
using LolTeam.Contracts.Riot;
using LolTeam.Contracts.Teams;

namespace LolTeam.Client.Services.Server
{

    public interface IServerClient
    {

        bool IsSignedIn { get; }// True while a sign-in is active.

        Task SetSignedInAsync(string Login, string Password, CancellationToken CancelToken);// Signs in; throws ApiException when the server refuses.

        Task SetRegisteredAsync(string Login, string Password, CancellationToken CancelToken);// Creates the account and signs in.

        Task SetSignedOutAsync(CancellationToken CancelToken);// Closes the session on the server (best effort) and forgets the tokens.

        Task<ResolveRiotIdResponse> GetAccountAsync(string GameName, string TagLine, PlatformRoute Platform, CancellationToken CancelToken);// Finds the PUUID of a Riot ID.

        Task<IReadOnlyList<string>> GetMatchIdsAsync(MatchIdsQuery Query, CancellationToken CancelToken);// One page of game identifiers of a player.

        Task<string> GetMatchJsonAsync(string MatchId, CancellationToken CancelToken);// Raw JSON of a game, exactly as Riot sent it.

        Task<SoloRankResponse> GetSoloRankAsync(string Puuid, PlatformRoute Platform, CancellationToken CancelToken);// Solo queue rank of a player, as it is now (Unranked when the player has none).

        Task<TeamDto?> GetTeamAsync(CancellationToken CancelToken);// The team of the signed-in user, or null when there is none.

        Task<TeamDto> SetTeamCreatedAsync(string Name, CancellationToken CancelToken);// Creates a team; the user becomes its captain.

        Task<TeamDto> SetSlotAsync(string TeamId, SetSlotRequest Request, CancellationToken CancelToken);// Puts a player in a slot.

        Task<TeamDto> SetSlotClearedAsync(string TeamId, ClearSlotRequest Request, CancellationToken CancelToken);// Empties a slot.

    }

}
