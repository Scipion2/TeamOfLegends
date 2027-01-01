// Builds the relative URL of a request: every path segment and query value is escaped.
using System;
using System.Collections.Generic;
using System.Text;

namespace ApiConnector.Http
{

    public static class UrlBuilder
    {

        public static string GetUrl(IReadOnlyList<string> Segments, IReadOnlyDictionary<string, string>? Query)
        {

            StringBuilder Builder=new StringBuilder();

            for(int Index=0; Index<Segments.Count; Index++)
            {

                string Segment=Segments[Index];

                // Empty and dot segments would change the path (traversal), so they are refused.
                if(string.IsNullOrEmpty(Segment) || Segment=="." || Segment=="..")
                    throw new ArgumentException("A path segment cannot be empty, '.' or '..'.", nameof(Segments));

                if(Index>0)
                    Builder.Append('/');

                Builder.Append(Uri.EscapeDataString(Segment));

            }

            if(Query is not null && Query.Count>0)
            {

                List<string> Keys=new List<string>(Query.Keys);

                // Sorted, so the same request always gives the same URL.
                Keys.Sort(StringComparer.Ordinal);

                for(int Index=0; Index<Keys.Count; Index++)
                {

                    Builder.Append(Index==0 ? '?' : '&');
                    Builder.Append(Uri.EscapeDataString(Keys[Index]));
                    Builder.Append('=');
                    Builder.Append(Uri.EscapeDataString(Query[Keys[Index]]));

                }

            }

            return Builder.ToString();

        }// Returns "seg1/seg2?key=value" with everything escaped.

    }

}
