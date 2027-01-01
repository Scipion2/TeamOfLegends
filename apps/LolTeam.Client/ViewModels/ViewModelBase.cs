// Base of the view models: tells the screen when a property changed.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace LolTeam.Client.ViewModels
{

    public abstract class ViewModelBase : INotifyPropertyChanged
    {

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void RaisePropertyChanged([CallerMemberName] string? PropertyName=null)
        {

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(PropertyName));

        }// Tells the screen to read the property again.

        protected bool SetField<T>(ref T Field, T Value, [CallerMemberName] string? PropertyName=null)
        {

            if(EqualityComparer<T>.Default.Equals(Field, Value))
                return false;

            Field=Value;
            RaisePropertyChanged(PropertyName);

            return true;

        }// Stores the value and notifies; false when the value did not change.

    }

}
