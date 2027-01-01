// Command that runs a method; the screen disables the button when CanExecute is false.
using System;
using System.Windows.Input;

namespace LolTeam.Client.ViewModels
{

    public sealed class RelayCommand : ICommand
    {

        private readonly Action ExecuteAction;
        private readonly Func<bool>? CanExecuteFunction;

        public RelayCommand(Action ExecuteAction, Func<bool>? CanExecuteFunction=null)
        {

            this.ExecuteAction=ExecuteAction;
            this.CanExecuteFunction=CanExecuteFunction;

        }// The method to run, and an optional condition.

        public event EventHandler? CanExecuteChanged;

        public bool CanExecute(object? Parameter)
        {

            return CanExecuteFunction is null || CanExecuteFunction();

        }// True when the command may run now.

        public void Execute(object? Parameter)
        {

            ExecuteAction();

        }// Runs the method.

        public void RaiseCanExecuteChanged()
        {

            CanExecuteChanged?.Invoke(this, EventArgs.Empty);

        }// Tells the screen to ask CanExecute again.

    }

}
