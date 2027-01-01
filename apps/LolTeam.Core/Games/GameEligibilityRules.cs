// Decides whether a game belongs to the team: exactly 5 players or substitutes of the team on the same side.
using System;
using System.Collections.Generic;
using LolTeam.Contracts.Enums;
using LolTeam.Contracts.Riot;
using LolTeam.Core.Model;
using LolTeam.Core.Rules;

namespace LolTeam.Core.Games
{

    public sealed class GameEligibilityRules
    {

        private const int TeamSize=5;

        private readonly TeamRulesOptions Options;

        public GameEligibilityRules(TeamRulesOptions? Options=null)
        {

            this.Options=Options??new TeamRulesOptions();

        }// Stores the options.

        public TeamParticipation? GetParticipation(MatchDto Match, Team Team)
        {

            Dictionary<string, SlotKind> Roster=new Dictionary<string, SlotKind>();

            for(int Index=0; Index<Team.Members.Count; Index++)
            {

                TeamSlot? Slot=Team.Members[Index].Slot;

                // Coaches never play: only players and substitutes count.
                if(Slot is not null && (Slot.Kind==SlotKind.Player || Slot.Kind==SlotKind.Substitute))
                    Roster[Team.Members[Index].Puuid]=Slot.Kind;

            }

            TeamSide[] Sides=new TeamSide[] { TeamSide.Blue, TeamSide.Red };

            for(int SideIndex=0; SideIndex<Sides.Length; SideIndex++)
            {

                List<string> Starters=new List<string>();
                List<string> Substitutes=new List<string>();

                for(int Index=0; Index<Match.Info.Participants.Count; Index++)
                {

                    ParticipantDto Participant=Match.Info.Participants[Index];

                    if(Participant.TeamId!=(int)Sides[SideIndex] || !Roster.TryGetValue(Participant.Puuid, out SlotKind Kind))
                        continue;

                    if(Kind==SlotKind.Player)
                        Starters.Add(Participant.Puuid);
                    else
                        Substitutes.Add(Participant.Puuid);

                }

                if(Starters.Count+Substitutes.Count==TeamSize)
                    return new TeamParticipation(Sides[SideIndex], Starters, Substitutes);

            }

            return null;

        }// The participation when the whole side (5 players) belongs to the team; null otherwise (4 members, opponents only...).

        public bool IsRemake(MatchDto Match)
        {

            if(Match.Info.GameDuration<Options.RemakeMaxDuration.TotalSeconds)
                return true;

            for(int Index=0; Index<Match.Info.Participants.Count; Index++)
            {

                if(Match.Info.Participants[Index].GameEndedInEarlySurrender)
                    return true;

            }

            return false;

        }// True for a game shorter than 5 minutes or ended by an early surrender.

    }

}
