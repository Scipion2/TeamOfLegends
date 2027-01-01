// Tests of the commands used by the screens.
using System;
using System.Threading;
using System.Threading.Tasks;
using LolTeam.Client.ViewModels;
using Xunit;

namespace LolTeam.Client.Tests
{

    public sealed class CommandTests
    {

        [Fact]
        public void RelayCommandRunsItsMethodWhenAllowed()
        {

            int Calls=0;
            bool Allowed=false;
            RelayCommand Command=new RelayCommand(()=>Calls++, ()=>Allowed);

            Assert.False(Command.CanExecute(null));

            Allowed=true;
            Command.Execute(null);

            Assert.True(Command.CanExecute(null));
            Assert.Equal(1, Calls);

        }// CanExecute follows the condition.

        [Fact]
        public void RelayCommandTellsWhenCanExecuteChanges()
        {

            int Notifications=0;
            RelayCommand Command=new RelayCommand(()=>{ });

            Command.CanExecuteChanged+=(Sender, Arguments)=>Notifications++;
            Command.RaiseCanExecuteChanged();

            Assert.Equal(1, Notifications);

        }// The screen is told to ask again.

        [Fact]
        public async Task AsyncCommandRunsAndReportsRunningState()
        {

            TaskCompletionSource Gate=new TaskCompletionSource();
            using AsyncRelayCommand Command=new AsyncRelayCommand(async CancelToken=>await Gate.Task);

            Task Run=Command.RunAsync();

            Assert.True(Command.IsRunning);
            Assert.False(Command.CanExecute(null));

            Gate.SetResult();
            await Run;

            Assert.False(Command.IsRunning);
            Assert.True(Command.CanExecute(null));
            Assert.Null(Command.Error);

        }// A second start is refused while running.

        [Fact]
        public async Task AsyncCommandDoesNotStartTwiceAtTheSameTime()
        {

            int Starts=0;
            TaskCompletionSource Gate=new TaskCompletionSource();

            using AsyncRelayCommand Command=new AsyncRelayCommand(async CancelToken=>
            {

                Starts++;
                await Gate.Task;

            });

            Task First=Command.RunAsync();

            await Command.RunAsync();

            Gate.SetResult();
            await First;

            Assert.Equal(1, Starts);

        }// The second call returns at once.

        [Fact]
        public async Task AsyncCommandCanBeCancelledWithoutError()
        {

            using AsyncRelayCommand Command=new AsyncRelayCommand(async CancelToken=>await Task.Delay(Timeout.Infinite, CancelToken));

            Task Run=Command.RunAsync();

            Command.Cancel();
            await Run;

            Assert.False(Command.IsRunning);
            Assert.Null(Command.Error);

        }// A cancellation is not an error.

        [Fact]
        public async Task AsyncCommandKeepsTheErrorAndCanRunAgain()
        {

            int Calls=0;

            using AsyncRelayCommand Command=new AsyncRelayCommand(CancelToken=>
            {

                Calls++;

                if(Calls==1)
                    throw new InvalidOperationException("boom");

                return Task.CompletedTask;

            });

            await Command.RunAsync();

            Assert.IsType<InvalidOperationException>(Command.Error);
            Assert.False(Command.IsRunning);

            await Command.RunAsync();

            Assert.Null(Command.Error);
            Assert.Equal(2, Calls);

        }// The error never reaches the screen, and the next run clears it.

        [Fact]
        public async Task AsyncCommandRespectsItsCondition()
        {

            using AsyncRelayCommand Command=new AsyncRelayCommand(CancelToken=>Task.CompletedTask, ()=>false);

            Assert.False(Command.CanExecute(null));

            await Command.RunAsync();

            Assert.Null(Command.Error);

        }// Nothing runs when the condition is false.

    }

}
