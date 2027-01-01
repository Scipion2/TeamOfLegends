// Rules of the places of a team. A member holds at most one place.
using System;
using System.Collections.Generic;
using LolTeam.Contracts.Enums;
using LolTeam.Core.Model;

namespace LolTeam.Core.Rules
{

    public sealed class SlotRules
    {

        private readonly TeamRulesOptions Options;

        public SlotRules(TeamRulesOptions? Options=null)
        {

            this.Options=Options??new TeamRulesOptions();

        }// Stores the options.

        public int GetSlotCapacity(SlotKind Kind)
        {

            return Options.SlotCapacities.TryGetValue(Kind, out int Capacity) ? Capacity : 0;

        }// Number of places of this kind.

        public IReadOnlyList<TeamSlot> GetFreeSlots(Team Team, SlotKind Kind)
        {

            List<TeamSlot> Free=new List<TeamSlot>();

            for(int Index=0; Index<GetSlotCapacity(Kind); Index++)
            {

                TeamSlot Candidate=new TeamSlot(Kind, Index);

                if(GetMemberInSlot(Team, Candidate) is null)
                    Free.Add(Candidate);

            }

            return Free;

        }// Places of this kind that nobody holds, in index order.

        public RuleResult<Team> SetMemberInSlot(Team Team, TeamMember Member, TeamSlot Slot)
        {

            if(Slot.Index<0 || Slot.Index>=GetSlotCapacity(Slot.Kind))
                return RuleResults.GetFailure<Team>(RuleError.SlotInvalid);

            TeamMember? Holder=GetMemberInSlot(Team, Slot);

            if(Holder is not null && Holder.Puuid!=Member.Puuid)
                return RuleResults.GetFailure<Team>(GetFreeSlots(Team, Slot.Kind).Count==0 ? RuleError.SlotFull : RuleError.SlotOccupied);

            List<TeamMember> Members=new List<TeamMember>();
            bool IsKnown=false;

            for(int Index=0; Index<Team.Members.Count; Index++)
            {

                TeamMember Current=Team.Members[Index];

                if(Current.Puuid==Member.Puuid)
                {

                    // The member moves: the former place becomes free because the member holds only this one.
                    Members.Add(Current with { Slot=Slot });
                    IsKnown=true;

                }
                else
                    Members.Add(Current);

            }

            if(!IsKnown)
                Members.Add(Member with { Slot=Slot });

            return RuleResults.GetSuccess<Team>(Team with { Members=Members });

        }// Puts the member in the place: a new member joins the team, an existing one moves.

        public RuleResult<Team> SetSlotCleared(Team Team, TeamSlot Slot)
        {

            if(Slot.Index<0 || Slot.Index>=GetSlotCapacity(Slot.Kind))
                return RuleResults.GetFailure<Team>(RuleError.SlotInvalid);

            TeamMember? Holder=GetMemberInSlot(Team, Slot);

            if(Holder is null)
                return RuleResults.GetFailure<Team>(RuleError.SlotEmpty);

            List<TeamMember> Members=new List<TeamMember>();

            for(int Index=0; Index<Team.Members.Count; Index++)
                Members.Add(Team.Members[Index].Puuid==Holder.Puuid ? Team.Members[Index] with { Slot=null } : Team.Members[Index]);

            return RuleResults.GetSuccess<Team>(Team with { Members=Members });

        }// Empties the place; its holder stays in the team without a place.

        private static TeamMember? GetMemberInSlot(Team Team, TeamSlot Slot)
        {

            for(int Index=0; Index<Team.Members.Count; Index++)
            {

                if(Team.Members[Index].Slot==Slot)
                    return Team.Members[Index];

            }

            return null;

        }// The member who holds the place, or null.

    }

}
