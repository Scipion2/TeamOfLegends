// Name and version of the application.
using System;
using System.Reflection;

namespace LolTeam.Client
{

    public static class AppInfo
    {

        public const string Name="Team of Legends";

        public static string GetVersion()
        {

            string? Informational=typeof(AppInfo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

            if(string.IsNullOrWhiteSpace(Informational))
                return "0.0.0";

            int PlusIndex=Informational.IndexOf('+', StringComparison.Ordinal);

            return PlusIndex<0 ? Informational : Informational.Substring(0, PlusIndex);

        }// Version without the build metadata that follows a plus sign.

    }

}
