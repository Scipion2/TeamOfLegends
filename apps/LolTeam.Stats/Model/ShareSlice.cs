// One slice of a distribution (games per champion or per player). The slice that gathers every smaller entry has IsOthers set and an empty key.
using System;

namespace LolTeam.Stats.Model
{

    public sealed record ShareSlice(string Key, int Games, bool IsOthers);

}
