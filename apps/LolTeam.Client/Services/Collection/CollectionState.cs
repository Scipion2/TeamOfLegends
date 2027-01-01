// Where the collection stands.
using System;

namespace LolTeam.Client.Services.Collection
{

    public enum CollectionState
    {

        Idle,
        Running,
        Completed,
        Cancelled,
        Failed,
        NotSignedIn,
        NoTeam,

    }

}
