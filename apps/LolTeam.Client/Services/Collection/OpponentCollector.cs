// Builds the opponents of a team game: the champion and the position of each player of the other side and, for recent games, his solo queue rank read from the server. No identity is kept.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ApiConnector.Errors;
using LolTeam.Client.LocalData;
using LolTeam.Client.Services.Server;
using LolTeam.Contracts.Enums;
using LolTeam.Contracts.Riot;
using LolTeam.Core.Games;
using LolTeam.Core.Riot;

namespace LolTeam.Client.Services.Collection
{

    public sealed class OpponentCollector
    {

        private readonly IServerClient Server;
        private readonly PlatformRoute Platform;

        public OpponentCollector(IServerClient Server, PlatformRoute Platform)
        {

            this.Server=Server;
            this.Platform=Platform;

        }// The server that gives the ranks and the platform of the players.

        public async Task<IReadOnlyList<StoredOpponent>> GetOpponentsAsync(MatchDto Match, TeamSide TeamSide, DateTimeOffset GameStart, DateTimeOffset Now, CancellationToken CancelToken)
        {

            bool IsRankWanted=CollectionPolicy.GetIsOpponentRankWanted(GameStart, Now);
            List<StoredOpponent> Opponents=new List<StoredOpponent>();

            for(int Index=0; Index<Match.Info.Participants.Count; Index++)
            {

                ParticipantDto Participant=Match.Info.Participants[Index];

                if(Participant.TeamId==(int)TeamSide)
                    continue;

                StoredRank? Rank=IsRankWanted ? await GetRankAsync(Participant.Puuid, Now, CancelToken) : null;

                Opponents.Add(new StoredOpponent(Opponents.Count, PositionMapping.GetPosition(Participant.TeamPosition), Participant.ChampionName, Rank));

            }

            return Opponents;

        }// Opponents in the order of the game; the rank is null for old games or when Riot refuses it for good.

        private async Task<StoredRank?> GetRankAsync(string Puuid, DateTimeOffset Now, CancellationToken CancelToken)
        {

            try
            {

                SoloRankResponse Response=await Server.GetSoloRankAsync(Puuid, Platform, CancelToken);

                return new StoredRank(Response.Tier, Response.Division, Response.LeaguePoints, Now);

            }
            catch(ApiException Failure) when(!Failure.IsTransient)
            {

                // A refusal that will not change (for example an unknown player): the rank stays unknown. A temporary problem is not caught: the collection retries later, before the game is stored.
                return null;

            }

        }// The rank of a player now, or null when it cannot be read for good.

    }

}
