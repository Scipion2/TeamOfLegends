// Test clock that only moves when the test says so.
using System;

namespace ApiConnector.Tests.Support
{

    internal sealed class ManualTimeProvider : TimeProvider
    {

        private DateTimeOffset Now;

        public ManualTimeProvider()
        {

            Now=new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

        }// Starts at a fixed date.

        public override DateTimeOffset GetUtcNow()
        {

            return Now;

        }// Returns the simulated time.

        public void SetAdvance(TimeSpan Duration)
        {

            Now=Now+Duration;

        }// Moves the clock forward.

    }

}
