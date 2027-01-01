// A clock the tests move by hand. The local time zone is UTC, so local and UTC times are the same.
using System;

namespace LolTeam.Client.Tests.Support
{

    internal sealed class ManualTimeProvider : TimeProvider
    {

        private DateTimeOffset Now;

        public ManualTimeProvider(DateTimeOffset Start)
        {

            Now=Start;

        }// The starting time.

        public override TimeZoneInfo LocalTimeZone
        {

            get
            {

                return TimeZoneInfo.Utc;

            }

        }// UTC, for predictable tests.

        public override DateTimeOffset GetUtcNow()
        {

            return Now;

        }// The current time.

        public void SetAdvanced(TimeSpan Duration)
        {

            Now=Now.Add(Duration);

        }// Moves the clock forward.

    }

}
