// Response whose body was deserialized into a value.
using System;
using System.Collections.Generic;
using System.Net;

namespace ApiConnector.Model
{

    // Value is the default value of T when the body is empty.
    public sealed record ApiResponse<T>(HttpStatusCode StatusCode, T? Value, IReadOnlyDictionary<string, string> Headers);

}
