// A statistics source that returns lines set by the test and remembers how it was called.
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using LolTeam.Client.Services.Stats;
using LolTeam.Stats.Model;

namespace LolTeam.Client.Tests.Support
{

    internal sealed class FakeStatsSource : IStatsSource
    {

        public List<PlayerGameLine> Lines { get; }=new List<PlayerGameLine>();

        public List<(DateTimeOffset? First, DateTimeOffset? Last)> Calls { get; }=new List<(DateTimeOffset? First, DateTimeOffset? Last)>();

        public Exception? Failure { get; set; }

        public Task<IReadOnlyList<PlayerGameLine>> GetLinesAsync(DateTimeOffset? FirstDate, DateTimeOffset? LastDate, CancellationToken CancelToken)
        {

            Calls.Add((FirstDate, LastDate));

            if(Failure is not null)
                return Task.FromException<IReadOnlyList<PlayerGameLine>>(Failure);

            List<PlayerGameLine> Kept=new List<PlayerGameLine>();

            for(int Index=0; Index<Lines.Count; Index++)
            {

                if((FirstDate is null || Lines[Index].GameStart>=FirstDate) && (LastDate is null || Lines[Index].GameStart<=LastDate))
                    Kept.Add(Lines[Index]);

            }

            return Task.FromResult<IReadOnlyList<PlayerGameLine>>(Kept);

        }// Lines between the two dates, like the real source.

    }

}
