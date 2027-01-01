// Builds the statistic lines of a game for a team. Team games need the five players of one side; solo queue games count for the players who opted in.
using System;
using System.Collections.Generic;
using LolTeam.Contracts.Enums;
using LolTeam.Contracts.Riot;
using LolTeam.Core.Games;
using LolTeam.Core.Model;
using LolTeam.Stats.Model;

namespace LolTeam.Client.Services.Collection
{

    public sealed class TeamLineBuilder
    {

        private readonly Team Team;
        private readonly QueueCatalog Queues;
        private readonly GameEligibilityRules Eligibility;
        private readonly GameLineBuilder Builder;
        private readonly int LinesVersion;

        public TeamLineBuilder(Team Team, QueueCatalog Queues, int LinesVersion)
        {

            this.Team=Team;
            this.Queues=Queues;
            this.LinesVersion=LinesVersion;
            Eligibility=new GameEligibilityRules();
            Builder=new GameLineBuilder(Queues, Eligibility);

        }// The team whose games are read, the queue catalog, and the version of the line format.

        public IReadOnlyList<PlayerGameLine> GetLines(MatchDto Match)
        {

            List<TeamParticipation> Participations=new List<TeamParticipation>();

            if(Queues.GetKind(Match.Info.QueueId)==QueueKind.SoloQueue)
            {

                Participations.AddRange(GetSoloParticipations(Match));

            }
            else
            {

                TeamParticipation? Participation=Eligibility.GetParticipation(Match, Team);

                if(Participation is not null)
                    Participations.Add(Participation);

            }

            List<PlayerGameLine> Lines=new List<PlayerGameLine>();

            for(int Index=0; Index<Participations.Count; Index++)
                Lines.AddRange(Builder.GetLines(Match, Participations[Index], LinesVersion));

            return Lines;

        }// Lines of the game; empty when the game does not concern the team.

        public TeamParticipation? GetTeamParticipation(MatchDto Match)
        {

            if(Queues.GetKind(Match.Info.QueueId)==QueueKind.SoloQueue)
                return null;

            return Eligibility.GetParticipation(Match, Team);

        }// How the team took part in a team game (Flex, 5v5, Clash); null for solo queue or when the game does not concern the team.

        private List<TeamParticipation> GetSoloParticipations(MatchDto Match)
        {

            Dictionary<string, SlotKind> Roster=new Dictionary<string, SlotKind>();

            for(int Index=0; Index<Team.Members.Count; Index++)
            {

                TeamMember Member=Team.Members[Index];

                if(Member.IsSoloQueueOptIn && Member.Slot is not null && (Member.Slot.Kind==SlotKind.Player || Member.Slot.Kind==SlotKind.Substitute))
                    Roster[Member.Puuid]=Member.Slot.Kind;

            }

            TeamSide[] Sides=new TeamSide[] { TeamSide.Blue, TeamSide.Red };
            List<TeamParticipation> Found=new List<TeamParticipation>();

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

                if(Starters.Count+Substitutes.Count>0)
                    Found.Add(new TeamParticipation(Sides[SideIndex], Starters, Substitutes));

            }

            return Found;

        }// One participation per side holding players who opted in to solo queue.

    }

}
