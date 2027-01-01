// Paths of the server API (relative to its base address). Segments between braces are replaced by the caller.
using System;

namespace LolTeam.Contracts.Routes
{

    public static class ApiRoutes
    {

        public const string AuthRegister="auth/register";
        public const string AuthLogin="auth/login";
        public const string AuthRefresh="auth/refresh";
        public const string AuthLogout="auth/logout";

        public const string RiotAccountByRiotId="riot/account/by-riot-id";
        public const string RiotMatchIds="riot/matches/ids";
        public const string RiotMatch="riot/matches/{matchId}";
        public const string RiotSoloRank="riot/ranks/solo";

        public const string Teams="teams";
        public const string Team="teams/{id}";
        public const string TeamSlots="teams/{id}/slots";
        public const string TeamCaptain="teams/{id}/captain";
        public const string TeamVacation="teams/{id}/vacation";
        public const string TeamVotes="teams/{id}/votes";

    }

}
