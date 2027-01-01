// Reads the solo queue rank of the team members. A rank is read once, then only when the player asks for it again.
using System;
using System.Threading;
using System.Threading.Tasks;
using ApiConnector.Errors;
using LolTeam.Client.LocalData;
using LolTeam.Client.Services.Server;
using LolTeam.Contracts.Enums;
using LolTeam.Contracts.Riot;
using LolTeam.Core.Model;

namespace LolTeam.Client.Services.Collection
{

    public sealed class MemberRankService
    {

        private readonly IServerClient Server;
        private readonly IMemberRankRepository Repository;
        private readonly TimeProvider Time;

        public MemberRankService(IServerClient Server, IMemberRankRepository Repository, TimeProvider Time)
        {

            this.Server=Server;
            this.Repository=Repository;
            this.Time=Time;

        }// The server, the storage and the clock.

        public async Task SetMissingRanksReadAsync(Team Team, PlatformRoute Platform, CancellationToken CancelToken)
        {

            for(int Index=0; Index<Team.Members.Count; Index++)
            {

                TeamMember Member=Team.Members[Index];

                // Only the members who play or substitute matter for the team level.
                if(Member.Slot is null || (Member.Slot.Kind!=SlotKind.Player && Member.Slot.Kind!=SlotKind.Substitute))
                    continue;

                if(await Repository.GetRankAsync(Member.Puuid, CancelToken) is not null)
                    continue;

                await SetRankRefreshedAsync(Member.Puuid, Platform, CancelToken);

            }

        }// Reads the rank of every playing member who has none stored yet. A member whose rank cannot be read now is tried again at the next run.

        public async Task<bool> SetRankRefreshedAsync(string Puuid, PlatformRoute Platform, CancellationToken CancelToken)
        {

            try
            {

                SoloRankResponse Response=await Server.GetSoloRankAsync(Puuid, Platform, CancelToken);

                await Repository.SetRankStoredAsync(Puuid, new StoredRank(Response.Tier, Response.Division, Response.LeaguePoints, Time.GetUtcNow()), CancelToken);

                return true;

            }
            catch(ApiException)
            {

                return false;

            }

        }// Reads the rank again and stores it; false when the server could not give it (the old rank is kept).

    }

}
