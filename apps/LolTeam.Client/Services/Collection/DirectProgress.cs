// Progress reporter that calls its handler at once, on the calling thread. The standard Progress<T> class posts the call to another thread, so a late report could arrive after the end of the run and overwrite its final status.
using System;

namespace LolTeam.Client.Services.Collection
{

    internal sealed class DirectProgress<T> : IProgress<T>
    {

        private readonly Action<T> Handler;

        public DirectProgress(Action<T> Handler)
        {

            this.Handler=Handler;

        }// What to do with each report.

        public void Report(T Value)
        {

            Handler(Value);

        }// Calls the handler before returning, so reports and the final status stay in order.

    }

}
