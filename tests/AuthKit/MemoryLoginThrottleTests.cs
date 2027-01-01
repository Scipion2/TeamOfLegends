// Tests of the in-memory login throttle.
using System;
using AuthKit.Tests.Support;
using AuthKit.Throttle;
using Xunit;

namespace AuthKit.Tests
{

    public sealed class MemoryLoginThrottleTests
    {

        [Fact]
        public void FiveFailuresLockTheKeyForFifteenMinutes()
        {

            ManualTimeProvider Clock=new ManualTimeProvider();
            MemoryLoginThrottle Throttle=new MemoryLoginThrottle(Clock);

            for(int Index=0; Index<4; Index++)
                Throttle.SetFailure("alice");

            Assert.False(Throttle.IsLocked("alice"));

            Throttle.SetFailure("alice");

            Assert.True(Throttle.IsLocked("alice"));

            Clock.SetAdvance(TimeSpan.FromMinutes(14));

            Assert.True(Throttle.IsLocked("alice"));

            Clock.SetAdvance(TimeSpan.FromMinutes(1));

            Assert.False(Throttle.IsLocked("alice"));

        }// Locked at the fifth failure, free exactly 15 minutes later.

        [Fact]
        public void FailuresOutsideTheWindowAreForgotten()
        {

            ManualTimeProvider Clock=new ManualTimeProvider();
            MemoryLoginThrottle Throttle=new MemoryLoginThrottle(Clock);

            for(int Index=0; Index<4; Index++)
                Throttle.SetFailure("alice");

            Clock.SetAdvance(TimeSpan.FromMinutes(16));
            Throttle.SetFailure("alice");

            Assert.False(Throttle.IsLocked("alice"));

        }// Four old failures plus one new one do not lock.

        [Fact]
        public void SuccessResetsTheCounterAndKeysAreIndependent()
        {

            MemoryLoginThrottle Throttle=new MemoryLoginThrottle(new ManualTimeProvider());

            for(int Index=0; Index<4; Index++)
                Throttle.SetFailure("alice");

            Throttle.SetSuccess("alice");
            Throttle.SetFailure("alice");

            Assert.False(Throttle.IsLocked("alice"));

            for(int Index=0; Index<5; Index++)
                Throttle.SetFailure("bob");

            Assert.True(Throttle.IsLocked("bob"));
            Assert.False(Throttle.IsLocked("alice"));

        }// Bob's lock does not touch Alice.

    }

}
