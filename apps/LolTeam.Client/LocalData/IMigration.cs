// One step of the database structure. Steps are applied in order of Version, each only once.
using System;

namespace LolTeam.Client.LocalData
{

    internal interface IMigration
    {

        int Version { get; }// Number of the step (1, 2, 3...), stored in the database after the step is applied.

        string Script { get; }// SQL statements of the step.

    }

}
