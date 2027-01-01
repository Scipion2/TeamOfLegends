// Reason why a rule refused an operation.
using System;

namespace LolTeam.Core.Rules
{

    public enum RuleError
    {

        // Every place of this kind is taken.
        SlotFull,

        // This place is taken by another member.
        SlotOccupied,

        // The place does not exist (index out of range).
        SlotInvalid,

        // Nobody holds this place.
        SlotEmpty,
        MemberUnknown,
        NotCaptain,
        VacationActive,
        VacationNotActive,

        // The minimum delay since the end of the last vacation has not passed.
        VacationCooldown,

        // The vacation was already renewed the maximum number of times.
        VacationLimitReached,
        VoteNotAllowed,
        VoteAlreadyOpen,
        NoOpenVote,
        VoteClosed,
        BallotNotAllowed,
        AlreadyVoted,
        CandidateUnknown,

    }

}
