// Maps Riot queue identifiers to queue kinds. Data driven (queues.json), because Riot adds and removes queues.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using LolTeam.Contracts.Enums;

namespace LolTeam.Core.Games
{

    public sealed class QueueCatalog
    {

        private const string ResourceName="LolTeam.Core.Games.queues.json";

        private static readonly JsonSerializerOptions FileOptions=GetFileOptions();

        private sealed record QueueFile(IReadOnlyList<QueueDefinition> Queues);

        private readonly Dictionary<int, QueueDefinition> Definitions=new Dictionary<int, QueueDefinition>();

        public QueueCatalog(IEnumerable<QueueDefinition> Definitions)
        {

            List<QueueDefinition> Copy=new List<QueueDefinition>(Definitions);

            for(int Index=0; Index<Copy.Count; Index++)
                this.Definitions[Copy[Index].QueueId]=Copy[Index];

        }// Builds the catalog; a later definition replaces an earlier one with the same identifier.

        public QueueKind GetKind(int QueueId)
        {

            return Definitions.TryGetValue(QueueId, out QueueDefinition? Found) ? Found.Kind : QueueKind.Other;

        }// Kind of the queue; an unknown queue is Other.

        public QueueDefinition? GetDefinition(int QueueId)
        {

            return Definitions.TryGetValue(QueueId, out QueueDefinition? Found) ? Found : null;

        }// The definition, or null when the queue is unknown.

        public IReadOnlyList<int> GetQueueIds(QueueKind Kind)
        {

            List<QueueDefinition> All=new List<QueueDefinition>(Definitions.Values);
            List<int> Identifiers=new List<int>();

            for(int Index=0; Index<All.Count; Index++)
            {

                if(All[Index].Kind==Kind)
                    Identifiers.Add(All[Index].QueueId);

            }

            Identifiers.Sort();

            return Identifiers;

        }// Identifiers of every queue of a kind, in ascending order (empty when there is none).

        public static QueueCatalog GetFromJson(string Json)
        {

            QueueFile? File=JsonSerializer.Deserialize<QueueFile>(Json, FileOptions);

            if(File is null)
                throw new JsonException("The queue file is empty.");

            return new QueueCatalog(File.Queues);

        }// Reads a queue file: { "queues": [ { "queueId": 420, "kind": "SoloQueue", "description": "..." } ] }.

        private static JsonSerializerOptions GetFileOptions()
        {

            JsonSerializerOptions Options=new JsonSerializerOptions(JsonSerializerDefaults.Web);

            Options.Converters.Add(new JsonStringEnumConverter());

            return Options;

        }// Web defaults plus text enumerations.

        public static QueueCatalog GetEmbedded()
        {

            using Stream? Input=Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName);

            if(Input is null)
                throw new InvalidOperationException("The embedded queue file is missing.");

            using StreamReader Reader=new StreamReader(Input);

            return GetFromJson(Reader.ReadToEnd());

        }// The catalog shipped with the application.

    }

}
