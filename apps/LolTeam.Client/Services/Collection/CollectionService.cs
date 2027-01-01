// Runs one collection: reads the team from the server, downloads the games that are not stored yet, writes them to the database, and rebuilds the lines of games stored with an older line format.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ApiConnector.Errors;
using ApiDataBridge.Checkpoints;
using ApiDataBridge.Engine;
using ApiDataBridge.Model;
using LolTeam.Client.LocalData;
using LolTeam.Client.Services.Server;
using LolTeam.Contracts.Enums;
using LolTeam.Contracts.Json;
using LolTeam.Contracts.Riot;
using LolTeam.Contracts.Teams;
using LolTeam.Core.Games;
using LolTeam.Core.Mapping;
using LolTeam.Core.Model;
using LolTeam.Stats.Model;
using Microsoft.Data.Sqlite;

namespace LolTeam.Client.Services.Collection
{

    public sealed class CollectionService : ICollectionService
    {

        // Version of the format of the statistic lines. Increase it when GameLineBuilder changes: stored games are then rebuilt from their raw JSON.
        public const int CurrentLinesVersion=2;

        private const string LastSuccessName="collection.lastSuccess";

        private readonly ISettingsStore Settings;
        private readonly IServerClient Server;
        private readonly QueueCatalog Queues;
        private readonly TimeProvider Time;
        private readonly Func<TimeSpan, CancellationToken, Task>? DelayFunction;
        private int RunningFlag;
        private CollectionStatus CurrentStatus=new CollectionStatus(CollectionState.Idle, 0, null);

        public CollectionService(ISettingsStore Settings, IServerClient Server, QueueCatalog Queues, TimeProvider Time, Func<TimeSpan, CancellationToken, Task>? DelayFunction=null)
        {

            this.Settings=Settings;
            this.Server=Server;
            this.Queues=Queues;
            this.Time=Time;
            this.DelayFunction=DelayFunction;

        }// The collaborators. DelayFunction is injectable so that tests do not wait on retries.

        public CollectionStatus Status
        {

            get
            {

                return CurrentStatus;

            }

        }// Current state.

        public event EventHandler? StatusChanged;

        public async Task<CollectionStatus> RunAsync(CancellationToken CancelToken)
        {

            // One run at a time: a manual refresh during a scheduled run changes nothing.
            if(Interlocked.Exchange(ref RunningFlag, 1)==1)
                return CurrentStatus;

            try
            {

                // The database calls are synchronous inside: the run goes to a background thread so that the screen never freezes.
                return await Task.Run(()=>GetRunAsync(CancelToken), CancellationToken.None);

            }
            finally
            {

                Interlocked.Exchange(ref RunningFlag, 0);

            }

        }// Runs a collection and returns its final status.

        public async Task<DateTimeOffset?> GetLastSuccessAsync(CancellationToken CancelToken)
        {

            SqliteDatabase Database=GetMigratedDatabase(Settings.GetSettings().DatabasePath);
            string? Stored=await new SqliteCheckpointStore(Database).GetResumeTokenAsync(LastSuccessName, CancelToken);

            if(Stored is not null && DateTimeOffset.TryParse(Stored, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset Parsed))
                return Parsed;

            return null;

        }// Read from the database, so it survives a restart.

        private static SqliteDatabase GetMigratedDatabase(string Path)
        {

            SqliteDatabase Database=new SqliteDatabase(Path);

            Database.SetMigrated();

            return Database;

        }// Opens the database and brings its structure up to date.

        private CollectionStatus SetStatus(CollectionState State, long NewMatches, string? Detail)
        {

            CurrentStatus=new CollectionStatus(State, NewMatches, Detail);
            StatusChanged?.Invoke(this, EventArgs.Empty);

            return CurrentStatus;

        }// Stores the new state and tells the listeners.

        private async Task<CollectionStatus> GetRunAsync(CancellationToken CancelToken)
        {

            if(!Server.IsSignedIn)
                return SetStatus(CollectionState.NotSignedIn, 0, null);

            SetStatus(CollectionState.Running, 0, null);

            try
            {

                AppSettings Current=Settings.GetSettings();
                TeamDto? Dto=await Server.GetTeamAsync(CancelToken);

                if(Dto is null)
                    return SetStatus(CollectionState.NoTeam, 0, null);

                Team Team=TeamMapper.GetTeam(Dto);
                SqliteDatabase Database=GetMigratedDatabase(Current.DatabasePath);
                SqliteMatchRepository Repository=new SqliteMatchRepository(Database);
                SqliteCheckpointStore Checkpoints=new SqliteCheckpointStore(Database);
                TeamLineBuilder LineBuilder=new TeamLineBuilder(Team, Queues, CurrentLinesVersion);
                DateTimeOffset RunStart=Time.GetUtcNow();

                await SetLinesRebuiltAsync(Repository, LineBuilder, CancelToken);
                await new MemberRankService(Server, new SqliteMemberRankRepository(Database), Time).SetMissingRanksReadAsync(Team, Current.Region, CancelToken);

                DateTimeOffset Backlog=CollectionPolicy.GetBacklogStart(Dto.CreatedAt);
                string? LastText=await Checkpoints.GetResumeTokenAsync(LastSuccessName, CancelToken);
                DateTimeOffset Start=Backlog;

                // After a first complete run only the recent past is listed again (one day of margin), not the whole backlog.
                if(LastText is not null && DateTimeOffset.TryParse(LastText, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset Last) && Last.AddDays(-1)>Backlog)
                    Start=Last.AddDays(-1);

                HashSet<QueueKind> Kinds=new HashSet<QueueKind>(Current.CollectedQueueKinds);
                CollectionRequest Request=new CollectionRequest(Team, Kinds, Current.Region, Start, RunStart, CurrentLinesVersion);
                TeamMatchSource Source=new TeamMatchSource(Server, Repository, Queues, LineBuilder, new OpponentCollector(Server, Current.Region), Request);

                Pipeline<CollectedMatch> Pipeline=new Pipeline<CollectedMatch>(
                    Source,
                    new SqliteMatchSink(Repository),
                    new MemoryCheckpointStore(),
                    new PipelineOptions { Name="collection", RetryFilter=GetIsRetryable },
                    DelayFunction);

                DirectProgress<PipelineProgress> Reporter=new DirectProgress<PipelineProgress>(Report=>SetStatus(CollectionState.Running, Report.ItemsWritten, null));
                PipelineResult Result=await Pipeline.RunAsync(Reporter, CancelToken);

                if(Result.Status==PipelineStatus.Cancelled)
                    return SetStatus(CollectionState.Cancelled, Result.ItemsWritten, null);

                if(Result.Status==PipelineStatus.Failed)
                    return SetStatus(CollectionState.Failed, Result.ItemsWritten, GetMessage(Result.Error));

                // Skipped games (unreadable JSON) do not stop the run: they are tried again next time because no success date covers them.
                if(Source.SkippedMatchIds.Count==0)
                    await Checkpoints.SetResumeTokenAsync(LastSuccessName, RunStart.ToString("O", CultureInfo.InvariantCulture), CancelToken);

                return SetStatus(CollectionState.Completed, Result.ItemsWritten, Source.SkippedMatchIds.Count==0 ? null : string.Join(", ", Source.SkippedMatchIds));

            }
            catch(OperationCanceledException)
            {

                return SetStatus(CollectionState.Cancelled, CurrentStatus.NewMatches, null);

            }
            catch(ApiException Failure)
            {

                return SetStatus(CollectionState.Failed, CurrentStatus.NewMatches, ServerClient.GetErrorMessage(Failure));

            }
            catch(Exception Failure) when(Failure is SqliteException or IOException or UnauthorizedAccessException or InvalidOperationException)
            {

                return SetStatus(CollectionState.Failed, CurrentStatus.NewMatches, Failure.Message);

            }

        }// The whole run; every expected problem becomes a status.

        private static bool GetIsRetryable(Exception Error)
        {

            // A 4xx answer (except 429) will not change by trying again; a network problem or a 5xx might.
            if(Error is ApiException Api)
                return Api.IsTransient;

            return PipelineOptions.IsRetryableByDefault(Error);

        }// Decides whether the pipeline tries again.

        private static string GetMessage(Exception? Error)
        {

            if(Error is ApiException Api)
                return ServerClient.GetErrorMessage(Api);

            return Error?.Message??"Unknown error";

        }// Message to show for a failed run.

        private async Task SetLinesRebuiltAsync(SqliteMatchRepository Repository, TeamLineBuilder LineBuilder, CancellationToken CancelToken)
        {

            IReadOnlyList<string> Outdated=await Repository.GetOutdatedMatchIdsAsync(CurrentLinesVersion, CancelToken);

            for(int Index=0; Index<Outdated.Count; Index++)
            {

                string? Json=await Repository.GetRawJsonAsync(Outdated[Index], CancelToken);

                if(Json is null)
                    continue;

                try
                {

                    MatchDto Match=RiotJson.GetMatch(Json);

                    await Repository.SetLinesReplacedAsync(Outdated[Index], CurrentLinesVersion, LineBuilder.GetLines(Match), CancelToken);

                }
                catch(JsonException)
                {

                    // A damaged stored game stays as it is; it does not stop the collection.

                }

            }

        }// Rebuilds the lines of games stored with another version of the line format, from their raw JSON (with the current team).

    }

}
