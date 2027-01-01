// Rules about member activity: a member is active when connected within the activity window.
using System;
using System.Collections.Generic;
using LolTeam.Core.Model;

namespace LolTeam.Core.Rules
{

    public sealed class ActivityRules
    {

        private readonly TeamRulesOptions Options;

        public ActivityRules(TeamRulesOptions? Options=null)
        {

            this.Options=Options??new TeamRulesOptions();

        }// Stores the options.

        public bool IsMemberActive(TeamMember Member, DateTimeOffset Now)
        {

            return Now-Member.LastActiveAt<=Options.ActiveMemberWindow;

        }// True when the last connection is at most 14 days old (exactly 14 days still counts).

        public IReadOnlyList<TeamMember> GetActiveMembers(Team Team, DateTimeOffset Now)
        {

            List<TeamMember> Active=new List<TeamMember>();

            for(int Index=0; Index<Team.Members.Count; Index++)
            {

                if(IsMemberActive(Team.Members[Index], Now))
                    Active.Add(Team.Members[Index]);

            }

            return Active;

        }// Members who are active at this moment.

    }

}
