// Sink of the collection: stores each game with its lines. Writing a game again replaces it, so a batch can safely be written twice.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ApiDataBridge.Abstractions;
using LolTeam.Client.LocalData;

namespace LolTeam.Client.Services.Collection
{

    public sealed class SqliteMatchSink : IDataSink<CollectedMatch>
    {

        private readonly IMatchRepository Repository;

        public SqliteMatchSink(IMatchRepository Repository)
        {

            this.Repository=Repository;

        }// The repository that stores the games.

        public async Task SetBatchAsync(IReadOnlyList<CollectedMatch> Items, CancellationToken CancelToken)
        {

            for(int Index=0; Index<Items.Count; Index++)
                await Repository.SetMatchStoredAsync(Items[Index].Match, Items[Index].Lines, Items[Index].Opponents, CancelToken);

        }// Stores the games one after the other (each one in its own transaction).

    }

}
