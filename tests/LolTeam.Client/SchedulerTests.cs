// Tests of the automatic collection schedule, with a clock moved by hand.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using LolTeam.Client.Services.Collection;
using LolTeam.Client.Tests.Support;
using Microsoft.Data.Sqlite;
using Xunit;

namespace LolTeam.Client.Tests
{

    public sealed class SchedulerTests
    {

        // Local time is UTC in these tests: 06:00 and 23:00 are the scheduled moments.
        private static DateTimeOffset GetAt(int Day, int Hour, int Minute=0)
        {

            return new DateTimeOffset(2027, 3, Day, Hour, Minute, 0, TimeSpan.Zero);

        }// A moment of March 2027.

        private static CollectionScheduler GetScheduler(FakeCollectionService Collection, ManualTimeProvider Time, Func<TimeSpan, CancellationToken, Task> Delay)
        {

            return new CollectionScheduler(Collection, Time, null, Delay);

        }// A scheduler with the default 06:00 and 23:00.

        [Theory]
        [InlineData(10, 3, 0, 9, 23)]
        [InlineData(10, 6, 0, 10, 6)]
        [InlineData(10, 12, 30, 10, 6)]
        [InlineData(10, 23, 0, 10, 23)]
        [InlineData(10, 23, 59, 10, 23)]
        public void LastDueTimeIsTheMostRecentScheduledMoment(int Day, int Hour, int Minute, int ExpectedDay, int ExpectedHour)
        {

            CollectionScheduler Scheduler=GetScheduler(new FakeCollectionService(), new ManualTimeProvider(GetAt(1, 0)), (Delay, Token)=>Task.CompletedTask);

            Assert.Equal(GetAt(ExpectedDay, ExpectedHour), Scheduler.GetLastDueTime(GetAt(Day, Hour, Minute)));

        }// Exactly at 06:00 counts as already due.

        [Theory]
        [InlineData(10, 3, 0, 10, 6)]
        [InlineData(10, 6, 0, 10, 23)]
        [InlineData(10, 12, 30, 10, 23)]
        [InlineData(10, 23, 0, 11, 6)]
        [InlineData(31, 23, 30, 32, 6)]
        public void NextDueTimeIsTheFirstScheduledMomentAfterNow(int Day, int Hour, int Minute, int ExpectedDay, int ExpectedHour)
        {

            CollectionScheduler Scheduler=GetScheduler(new FakeCollectionService(), new ManualTimeProvider(GetAt(1, 0)), (Delay, Token)=>Task.CompletedTask);
            DateTimeOffset Expected=new DateTimeOffset(2027, 3, 1, ExpectedHour, 0, 0, TimeSpan.Zero).AddDays(ExpectedDay-1);

            Assert.Equal(Expected, Scheduler.GetNextDueTime(GetAt(Day, Hour, Minute)));

        }// A new day starts at midnight, so day 32 is April 1st.

        [Fact]
        public void RunIsDueOnFirstLaunchAndWhenTheLastSuccessIsBeforeTheLastMoment()
        {

            CollectionScheduler Scheduler=GetScheduler(new FakeCollectionService(), new ManualTimeProvider(GetAt(1, 0)), (Delay, Token)=>Task.CompletedTask);

            Assert.True(Scheduler.GetIsRunDue(GetAt(10, 12), null));
            Assert.True(Scheduler.GetIsRunDue(GetAt(10, 12), GetAt(9, 23)));
            Assert.False(Scheduler.GetIsRunDue(GetAt(10, 12), GetAt(10, 6)));
            Assert.False(Scheduler.GetIsRunDue(GetAt(10, 12), GetAt(10, 7)));

        }// The application closed at 06:00 catches up when it opens at noon.

        [Fact]
        public async Task LoopRunsWhenDueThenWaitsUntilTheNextMoment()
        {

            ManualTimeProvider Time=new ManualTimeProvider(GetAt(10, 12));
            FakeCollectionService Collection=new FakeCollectionService();
            List<TimeSpan> Waits=new List<TimeSpan>();

            CollectionScheduler Scheduler=GetScheduler(Collection, Time, (Delay, Token)=>
            {

                Waits.Add(Delay);
                Time.SetAdvanced(Delay);

                return Waits.Count>=2 ? Task.FromCanceled(new CancellationToken(true)) : Task.CompletedTask;

            });

            await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>Scheduler.RunAsync(CancellationToken.None));

            // Noon: due (never succeeded), runs, then waits until 23:00. At 23:00 the fake success date is in the far future, so it is not due: waits until 06:00.
            Assert.Equal(1, Collection.RunCount);
            Assert.Equal(TimeSpan.FromHours(11), Waits[0]);
            Assert.Equal(TimeSpan.FromHours(7), Waits[1]);

        }// Run at noon, wait 11 hours, wait 7 hours.

        [Fact]
        public async Task NothingRunsWhenTheLastSuccessIsRecent()
        {

            ManualTimeProvider Time=new ManualTimeProvider(GetAt(10, 12));
            FakeCollectionService Collection=new FakeCollectionService { LastSuccess=GetAt(10, 8) };
            List<TimeSpan> Waits=new List<TimeSpan>();

            CollectionScheduler Scheduler=GetScheduler(Collection, Time, (Delay, Token)=>
            {

                Waits.Add(Delay);

                return Task.FromCanceled(new CancellationToken(true));

            });

            await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>Scheduler.RunAsync(CancellationToken.None));

            Assert.Equal(0, Collection.RunCount);
            Assert.Equal(TimeSpan.FromHours(11), Waits[0]);

        }// Already collected since 06:00.

        [Theory]
        [InlineData(CollectionState.Failed)]
        [InlineData(CollectionState.NotSignedIn)]
        [InlineData(CollectionState.NoTeam)]
        public async Task FailureIsRetriedAfterTheRetryDelay(CollectionState State)
        {

            ManualTimeProvider Time=new ManualTimeProvider(GetAt(10, 12));
            FakeCollectionService Collection=new FakeCollectionService { NextResult=new CollectionStatus(State, 0, "x") };
            List<TimeSpan> Waits=new List<TimeSpan>();

            CollectionScheduler Scheduler=GetScheduler(Collection, Time, (Delay, Token)=>
            {

                Waits.Add(Delay);

                return Task.FromCanceled(new CancellationToken(true));

            });

            await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>Scheduler.RunAsync(CancellationToken.None));

            Assert.Equal(TimeSpan.FromMinutes(30), Waits[0]);

        }// Not a tight loop, not a day of waiting.

        [Fact]
        public async Task UnreadableDatabaseDoesNotStopTheLoop()
        {

            ManualTimeProvider Time=new ManualTimeProvider(GetAt(10, 12));
            FakeCollectionService Collection=new FakeCollectionService { LastSuccessFailure=new SqliteException("broken", 1) };

            CollectionScheduler Scheduler=GetScheduler(Collection, Time, (Delay, Token)=>Task.FromCanceled(new CancellationToken(true)));

            await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>Scheduler.RunAsync(CancellationToken.None));

            Assert.Equal(1, Collection.RunCount);

        }// The collection itself will report the problem.

        [Fact]
        public async Task StartedLoopRunsInTheBackgroundAndStopsOnRequest()
        {

            ManualTimeProvider Time=new ManualTimeProvider(GetAt(10, 12));
            FakeCollectionService Collection=new FakeCollectionService();
            TaskCompletionSource Ran=new TaskCompletionSource();

            using CollectionScheduler Scheduler=GetScheduler(Collection, Time, async (Delay, Token)=>
            {

                Ran.TrySetResult();
                await Task.Delay(Timeout.Infinite, Token);

            });

            Assert.False(Scheduler.IsStarted);

            Scheduler.SetStarted();
            Scheduler.SetStarted();

            await Ran.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

            Assert.True(Scheduler.IsStarted);
            Assert.Equal(1, Collection.RunCount);

            Scheduler.SetStopped();

            Assert.False(Scheduler.IsStarted);

        }// Starting twice changes nothing.

    }

}
