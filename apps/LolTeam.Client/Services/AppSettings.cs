// Settings chosen by the user, saved in a small file.
using System;
using System.Collections.Generic;
using LolTeam.Contracts.Enums;

namespace LolTeam.Client.Services
{

    public sealed record AppSettings
    {

        public string DatabasePath { get; init; }=string.Empty;
        public string Language { get; init; }=Localizer.DefaultLanguage;
        public IReadOnlyList<QueueKind> CollectedQueueKinds { get; init; }=new List<QueueKind> { QueueKind.SoloQueue, QueueKind.Flex };
        public PlatformRoute Region { get; init; }=PlatformRoute.Euw1;

        // Address of the Team of Legends server (for example https://tol.example.org/); empty until the user enters it.
        public string ServerAddress { get; init; }=string.Empty;

    }

}
