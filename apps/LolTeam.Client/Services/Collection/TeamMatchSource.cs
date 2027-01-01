// Source of the collection: lists the game identifiers of every member for every wanted queue, merges them without duplicates, and downloads the games that are not stored yet.
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ApiDataBridge.Abstractions;
using ApiDataBridge.Model;
using LolTeam.Client.LocalData;
using LolTeam.Client.Services.Server;
using LolTeam.Contracts.Enums;
using LolTeam.Contracts.Json;
using LolTeam.Contracts.Riot;
using LolTeam.Core.Games;
using LolTeam.Core.Model;
using LolTeam.Stats.Model;

namespace LolTeam.Client.Services.Collection
{

    public sealed class TeamMatchSource : IDataSource<CollectedMatch>
    {

        // Riot returns at most 100 identifiers per page.
        private const int PageSize=100;

        private readonly IServerClient Server;
        private readonly IMatchRepository Repository;
        private readonly QueueCatalog Queues;
        private readonly TeamLineBuilder LineBuilder;
        private readonly OpponentCollector Opponents;
        private readonly CollectionRequest Request;
        private readonly int BatchSize;
        private readonly List<string> Skipped=new List<string>();

        public TeamMatchSource(IServerClient Server, IMatchRepository Repository, QueueCatalog Queues, TeamLineBuilder LineBuilder, OpponentCollector Opponents, CollectionRequest Request, int BatchSize=10)
        {

            this.Server=Server;
            this.Repository=Repository;
            this.Queues=Queues;
            this.LineBuilder=LineBuilder;
            this.Opponents=Opponents;
            this.Request=Request;
            this.BatchSize=BatchSize;

        }// The collaborators and the size of a batch (games written together).

        public IReadOnlyList<string> SkippedMatchIds
        {

            get
            {

                return Skipped;

            }

        }// Games whose JSON could not be read: they are left out and will be tried again at the next run.

        public async IAsyncEnumerable<DataBatch<CollectedMatch>> GetBatchesAsync(string? ResumeToken, [EnumeratorCancellation] CancellationToken CancelToken)
        {

            // Stored games are skipped below, so a run restarted after a failure does not download them again: no resume token is needed.
            List<string> Identifiers=await GetIdentifiersAsync(CancelToken);
            List<CollectedMatch> Batch=new List<CollectedMatch>();

            for(int Index=0; Index<Identifiers.Count; Index++)
            {

                CancelToken.ThrowIfCancellationRequested();

                if(await Repository.IsMatchStoredAsync(Identifiers[Index], CancelToken))
                    continue;

                string Json=await Server.GetMatchJsonAsync(Identifiers[Index], CancelToken);
                MatchDto Match;

                try
                {

                    Match=RiotJson.GetMatch(Json);

                }
                catch(JsonException)
                {

                    Skipped.Add(Identifiers[Index]);

                    continue;

                }

                IReadOnlyList<PlayerGameLine> Lines=LineBuilder.GetLines(Match);

                StoredMatch Stored=GetStoredMatch(Identifiers[Index], Match, Json);
                IReadOnlyList<StoredOpponent> GameOpponents=await GetOpponentsAsync(Match, Stored.GameStart, CancelToken);

                // A game without line is stored too (with its raw JSON): it is then known and never downloaded again.
                Batch.Add(new CollectedMatch(Stored, Lines, GameOpponents));

                if(Batch.Count>=BatchSize)
                {

                    yield return new DataBatch<CollectedMatch>(Batch, null);

                    Batch=new List<CollectedMatch>();

                }

            }

            if(Batch.Count>0)
                yield return new DataBatch<CollectedMatch>(Batch, null);

        }// Yields the new games by batches.

        private async Task<IReadOnlyList<StoredOpponent>> GetOpponentsAsync(MatchDto Match, DateTimeOffset GameStart, CancellationToken CancelToken)
        {

            TeamParticipation? Participation=LineBuilder.GetTeamParticipation(Match);

            if(Participation is null)
                return new List<StoredOpponent>();

            // The end of the window is the start of the run: it is "now" for the age of the game.
            return await Opponents.GetOpponentsAsync(Match, Participation.Side, GameStart, Request.WindowEnd, CancelToken);

        }// Opponents of a team game; none for solo queue games.

        private StoredMatch GetStoredMatch(string MatchId, MatchDto Match, string Json)
        {

            int Underscore=MatchId.IndexOf('_', StringComparison.Ordinal);
            string Platform=Underscore>0 ? MatchId.Substring(0, Underscore) : Request.Platform.ToString().ToUpperInvariant();

            return new StoredMatch(
                MatchId,
                Platform,
                DateTimeOffset.FromUnixTimeMilliseconds(Match.Info.GameCreation),
                Match.Info.QueueId,
                Match.Info.GameDuration,
                Request.LinesVersion,
                Json);

        }// The game as it is stored.

        private async Task<List<string>> GetIdentifiersAsync(CancellationToken CancelToken)
        {

            List<string> Identifiers=new List<string>();
            HashSet<string> Seen=new HashSet<string>();

            for(int MemberIndex=0; MemberIndex<Request.Team.Members.Count; MemberIndex++)
            {

                TeamMember Member=Request.Team.Members[MemberIndex];

                // Coaches and members without a place never play for the team.
                if(Member.Slot is null || (Member.Slot.Kind!=SlotKind.Player && Member.Slot.Kind!=SlotKind.Substitute))
                    continue;

                List<int> QueueIds=GetQueueIds(Member);

                for(int QueueIndex=0; QueueIndex<QueueIds.Count; QueueIndex++)
                {

                    for(int StartIndex=0;;StartIndex+=PageSize)
                    {

                        MatchIdsQuery Query=new MatchIdsQuery(Member.Puuid, Request.Platform, Request.WindowStart, Request.WindowEnd, QueueIds[QueueIndex], StartIndex, PageSize);
                        IReadOnlyList<string> Page=await Server.GetMatchIdsAsync(Query, CancelToken);

                        for(int Index=0; Index<Page.Count; Index++)
                        {

                            if(Seen.Add(Page[Index]))
                                Identifiers.Add(Page[Index]);

                        }

                        if(Page.Count<PageSize)
                            break;

                    }

                }

            }

            return Identifiers;

        }// Identifiers of every member and queue, each game once.

        private List<int> GetQueueIds(TeamMember Member)
        {

            List<int> QueueIds=new List<int>();
            QueueKind[] Kinds=Enum.GetValues<QueueKind>();

            for(int Index=0; Index<Kinds.Length; Index++)
            {

                if(!Request.Kinds.Contains(Kinds[Index]))
                    continue;

                // Solo queue is collected only for the players who agreed to it.
                if(Kinds[Index]==QueueKind.SoloQueue && !Member.IsSoloQueueOptIn)
                    continue;

                QueueIds.AddRange(Queues.GetQueueIds(Kinds[Index]));

            }

            return QueueIds;

        }// Riot queue identifiers to ask for, for one member.

    }

}
