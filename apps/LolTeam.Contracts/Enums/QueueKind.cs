// Kind of game queue, as far as the application is concerned.
using System;

namespace LolTeam.Contracts.Enums
{

    public enum QueueKind
    {

        SoloQueue,
        Flex,

        // Tournament draft style games (for example the "Ranked 5s" experiment).
        Tournament,
        Clash,
        Other,

    }

}
