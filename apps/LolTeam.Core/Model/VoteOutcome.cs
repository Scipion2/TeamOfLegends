// State or result of a captain vote.
using System;

namespace LolTeam.Core.Model
{

    public enum VoteOutcome
    {

        // Still open and still undecided.
        Pending,

        // More than half of the electorate voted yes: the candidate becomes captain.
        Elected,

        // The yes votes can no longer reach a majority (a tie counts as a rejection).
        Rejected,

        // The vote closed without a majority and without a certain rejection (not enough voters).
        Expired,

        // The captain became active again after the vote opened.
        Cancelled,

    }

}
