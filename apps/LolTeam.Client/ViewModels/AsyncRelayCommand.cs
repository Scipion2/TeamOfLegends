// Command that runs an asynchronous method. It cannot start twice at the same time, can be cancelled, and keeps the error of the last run.
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace LolTeam.Client.ViewModels
{

    public sealed class AsyncRelayCommand : ViewModelBase, ICommand
    {

        private readonly Func<CancellationToken, Task> ExecuteFunction;
        private readonly Func<bool>? CanExecuteFunction;
        private Action? CancelAction;
        private bool Running;
        private Exception? LastError;

        public AsyncRelayCommand(Func<CancellationToken, Task> ExecuteFunction, Func<bool>? CanExecuteFunction=null)
        {

            this.ExecuteFunction=ExecuteFunction;
            this.CanExecuteFunction=CanExecuteFunction;

        }// The method to run, and an optional condition.

        public event EventHandler? CanExecuteChanged;

        public bool IsRunning
        {

            get
            {

                return Running;

            }

        }// True while the method runs.

        public Exception? Error
        {

            get
            {

                return LastError;

            }

        }// Error of the last run, or null (a cancellation is not an error).

        public bool CanExecute(object? Parameter)
        {

            return !Running && (CanExecuteFunction is null || CanExecuteFunction());

        }// False while running, so a double click does nothing.

        public async void Execute(object? Parameter)
        {

            await RunAsync();

        }// Entry point for the screen; errors are kept in Error and never thrown into the screen.

        public async Task RunAsync()
        {

            if(!CanExecute(null))
                return;

            using CancellationTokenSource Source=new CancellationTokenSource();

            CancelAction=Source.Cancel;
            SetRunning(true);
            SetError(null);

            try
            {

                await ExecuteFunction(Source.Token);

            }
            catch(OperationCanceledException)
            {

                // Cancelling is a normal way to stop.

            }
#pragma warning disable CA1031 // The screen must never crash because of a command: the error is kept in Error instead.
            catch(Exception Failure)
#pragma warning restore CA1031
            {

                SetError(Failure);

            }
            finally
            {

                CancelAction=null;
                SetRunning(false);

            }

        }// Runs the method and waits for its end (the tests use this one).

        public void Cancel()
        {

            try
            {

                CancelAction?.Invoke();

            }
            catch(ObjectDisposedException)
            {

                // The run ended at the same moment: there is nothing left to cancel.

            }

        }// Asks the running method to stop.

        public void RaiseCanExecuteChanged()
        {

            CanExecuteChanged?.Invoke(this, EventArgs.Empty);

        }// Tells the screen to ask CanExecute again.

        private void SetRunning(bool Value)
        {

            Running=Value;
            RaisePropertyChanged(nameof(IsRunning));
            RaiseCanExecuteChanged();

        }// Updates the running state.

        private void SetError(Exception? Value)
        {

            LastError=Value;
            RaisePropertyChanged(nameof(Error));

        }// Keeps the error.

    }

}
