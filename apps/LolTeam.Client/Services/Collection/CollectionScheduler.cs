// Starts the collection at the start and at the end of each day, and catches up when the application was closed at that time.
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace LolTeam.Client.Services.Collection
{

    public sealed class CollectionScheduler : IDisposable
    {

        private readonly ICollectionService Collection;
        private readonly TimeProvider Time;
        private readonly ScheduleOptions Options;
        private readonly Func<TimeSpan, CancellationToken, Task> DelayFunction;
        private CancellationTokenSource? Cancellation;
        private Task? Loop;

        public CollectionScheduler(ICollectionService Collection, TimeProvider Time, ScheduleOptions? Options=null, Func<TimeSpan, CancellationToken, Task>? DelayFunction=null)
        {

            this.Collection=Collection;
            this.Time=Time;
            this.Options=Options??new ScheduleOptions();
            this.DelayFunction=DelayFunction??((Delay, CancelToken)=>Task.Delay(Delay, Time, CancelToken));

        }// The collection to run and the clock. DelayFunction is injectable so that tests do not wait.

        public bool IsStarted
        {

            get
            {

                return Loop is not null;

            }

        }// True while the automatic collection is active.

        public DateTimeOffset GetLastDueTime(DateTimeOffset Now)
        {

            DateTimeOffset Best=DateTimeOffset.MinValue;
            DateOnly Today=DateOnly.FromDateTime(Now.DateTime);

            for(int DayOffset=-1; DayOffset<=0; DayOffset++)
            {

                DateTimeOffset[] Candidates=new DateTimeOffset[] { GetAt(Today.AddDays(DayOffset), Options.StartOfDay), GetAt(Today.AddDays(DayOffset), Options.EndOfDay) };

                for(int Index=0; Index<Candidates.Length; Index++)
                {

                    if(Candidates[Index]<=Now && Candidates[Index]>Best)
                        Best=Candidates[Index];

                }

            }

            return Best;

        }// The most recent scheduled moment that is not in the future.

        public DateTimeOffset GetNextDueTime(DateTimeOffset Now)
        {

            DateTimeOffset Best=DateTimeOffset.MaxValue;
            DateOnly Today=DateOnly.FromDateTime(Now.DateTime);

            for(int DayOffset=0; DayOffset<=1; DayOffset++)
            {

                DateTimeOffset[] Candidates=new DateTimeOffset[] { GetAt(Today.AddDays(DayOffset), Options.StartOfDay), GetAt(Today.AddDays(DayOffset), Options.EndOfDay) };

                for(int Index=0; Index<Candidates.Length; Index++)
                {

                    if(Candidates[Index]>Now && Candidates[Index]<Best)
                        Best=Candidates[Index];

                }

            }

            return Best;

        }// The first scheduled moment after now.

        public bool GetIsRunDue(DateTimeOffset Now, DateTimeOffset? LastSuccess)
        {

            return LastSuccess is null || LastSuccess.Value<GetLastDueTime(Now);

        }// True when no collection succeeded since the last scheduled moment (first launch, or the application was closed then).

        public async Task RunAsync(CancellationToken CancelToken)
        {

            for(;;)
            {

                CancelToken.ThrowIfCancellationRequested();

                DateTimeOffset Now=Time.GetLocalNow();
                DateTimeOffset? Last=await GetLastSuccessSafeAsync(CancelToken);
                TimeSpan Wait;

                if(GetIsRunDue(Now, Last))
                {

                    CollectionStatus Result=await Collection.RunAsync(CancelToken);
                    DateTimeOffset After=Time.GetLocalNow();

                    // A success waits for the next scheduled moment; anything else tries again sooner.
                    Wait=Result.State==CollectionState.Completed ? GetNextDueTime(After)-After : Options.RetryDelay;

                }
                else
                {

                    Wait=GetNextDueTime(Now)-Now;

                }

                await DelayFunction(Wait, CancelToken);

            }

        }// The loop: run when due, then wait. It ends only by cancellation.

        public void SetStarted()
        {

            if(Loop is not null)
                return;

            Cancellation=new CancellationTokenSource();
            CancellationToken CancelToken=Cancellation.Token;

            Loop=Task.Run(()=>GetLoopAsync(CancelToken), CancellationToken.None);

        }// Starts the automatic collection (after a sign-in).

        public void SetStopped()
        {

            Cancellation?.Cancel();
            Cancellation?.Dispose();
            Cancellation=null;
            Loop=null;

        }// Stops it (after a sign-out).

        public void Dispose()
        {

            SetStopped();

        }// Stops the loop when the application closes.

        private DateTimeOffset GetAt(DateOnly Day, TimeSpan TimeOfDay)
        {

            DateTime Local=Day.ToDateTime(TimeOnly.FromTimeSpan(TimeOfDay));

            return new DateTimeOffset(Local, Time.LocalTimeZone.GetUtcOffset(Local));

        }// A local time of a given day, with the offset of that day.

        private async Task<DateTimeOffset?> GetLastSuccessSafeAsync(CancellationToken CancelToken)
        {

            try
            {

                return await Collection.GetLastSuccessAsync(CancelToken);

            }
            catch(Exception Failure) when(Failure is SqliteException or IOException or UnauthorizedAccessException or InvalidOperationException)
            {

                // An unreadable database is reported by the collection itself; here it only means "no known success".
                return null;

            }

        }// Last success, or null when the database cannot be read.

        private async Task GetLoopAsync(CancellationToken CancelToken)
        {

            try
            {

                await RunAsync(CancelToken);

            }
            catch(OperationCanceledException)
            {

                // Stopping is the normal end of the loop.

            }

        }// Runs the loop in the background and swallows only its cancellation.

    }

}
