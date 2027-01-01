// Tells whether a newer version of the application was published.
using System;
using System.Threading;
using System.Threading.Tasks;

namespace LolTeam.Client.Services.Updates
{

    public interface IUpdateChecker
    {

        Task<bool> GetIsUpdateAvailableAsync(CancellationToken CancelToken);// True when the latest published version is newer than the running one; false when unknown (no network, no release yet).

    }

}
