// In-memory login throttle: 5 failures within 15 minutes lock the key for 15 minutes.
using System;
using System.Collections.Generic;
using AuthKit.Abstractions;

namespace AuthKit.Throttle
{

    public sealed class MemoryLoginThrottle : ILoginThrottle
    {

        private sealed class KeyState
        {

            public List<DateTimeOffset> Failures { get; }=new List<DateTimeOffset>();
            public DateTimeOffset LockedUntil { get; set; }=DateTimeOffset.MinValue;

        }// Recent failures and lock deadline of one key.

        private const int SweepThreshold=10000;

        private readonly TimeProvider Time;
        private readonly int MaxFailures;
        private readonly TimeSpan FailureWindow;
        private readonly TimeSpan LockDuration;
        private readonly Dictionary<string, KeyState> States=new Dictionary<string, KeyState>();
        private readonly object StateLock=new object();

        public MemoryLoginThrottle(TimeProvider? Time=null, int MaxFailures=5, TimeSpan? FailureWindow=null, TimeSpan? LockDuration=null)
        {

            this.Time=Time??TimeProvider.System;
            this.MaxFailures=MaxFailures;
            this.FailureWindow=FailureWindow??TimeSpan.FromMinutes(15);
            this.LockDuration=LockDuration??TimeSpan.FromMinutes(15);

        }// Stores the settings.

        public bool IsLocked(string Key)
        {

            lock(StateLock)
            {

                return States.TryGetValue(Key, out KeyState? State) && State.LockedUntil>Time.GetUtcNow();

            }

        }// True until the lock deadline.

        public void SetFailure(string Key)
        {

            lock(StateLock)
            {

                DateTimeOffset Now=Time.GetUtcNow();

                if(States.Count>=SweepThreshold)
                    SetSweep(Now);

                if(!States.TryGetValue(Key, out KeyState? State))
                {

                    State=new KeyState();
                    States[Key]=State;

                }

                State.Failures.RemoveAll(Failure=>Failure<=Now-FailureWindow);
                State.Failures.Add(Now);

                if(State.Failures.Count>=MaxFailures)
                {

                    State.LockedUntil=Now+LockDuration;
                    State.Failures.Clear();

                }

            }

        }// Counts the failure; the fifth one inside the window locks the key.

        public void SetSuccess(string Key)
        {

            lock(StateLock)
            {

                States.Remove(Key);

            }

        }// Forgets the failures of the key.

        private void SetSweep(DateTimeOffset Now)
        {

            List<string> Stale=new List<string>();
            List<KeyValuePair<string, KeyState>> Entries=new List<KeyValuePair<string, KeyState>>(States);

            for(int EntryIndex=0; EntryIndex<Entries.Count; EntryIndex++)
            {

                KeyState Candidate=Entries[EntryIndex].Value;
                bool HasRecentFailure=Candidate.Failures.Count>0 && Candidate.Failures[Candidate.Failures.Count-1]>Now-FailureWindow;

                if(Candidate.LockedUntil<=Now && !HasRecentFailure)
                    Stale.Add(Entries[EntryIndex].Key);

            }

            for(int Index=0; Index<Stale.Count; Index++)
                States.Remove(Stale[Index]);

        }// Drops the keys that no longer hold anything, so that guessing many logins cannot fill the memory. Called with the lock held.

    }

}
