// Raw response: status, headers and body text.
using System;
using System.Collections.Generic;
using System.Net;

namespace ApiConnector.Model
{

    public sealed record ApiRawResponse(HttpStatusCode StatusCode, IReadOnlyDictionary<string, string> Headers, string Body);

}
