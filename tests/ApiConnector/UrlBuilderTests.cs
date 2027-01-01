// Tests of URL building and escaping.
using System;
using System.Collections.Generic;
using ApiConnector.Http;
using Xunit;

namespace ApiConnector.Tests
{

    public sealed class UrlBuilderTests
    {

        [Fact]
        public void SegmentsAreEscapedOneByOne()
        {

            string Url=UrlBuilder.GetUrl(new List<string> { "riot", "Jean Michel", "É/#1" }, null);

            Assert.Equal("riot/Jean%20Michel/%C3%89%2F%231", Url);

        }// A Riot ID can hold spaces, accents, a slash or a hash.

        [Fact]
        public void QueryIsSortedAndEscaped()
        {

            Dictionary<string, string> Query=new Dictionary<string, string>
            {

                { "start", "0" },
                { "count", "100" },
                { "name", "a b&c" },

            };

            string Url=UrlBuilder.GetUrl(new List<string> { "ids" }, Query);

            Assert.Equal("ids?count=100&name=a%20b%26c&start=0", Url);

        }// Same request, same URL.

        [Theory]
        [InlineData("")]
        [InlineData(".")]
        [InlineData("..")]
        public void UnsafeSegmentsAreRejected(string Segment)
        {

            Assert.Throws<ArgumentException>(()=>UrlBuilder.GetUrl(new List<string> { "a", Segment }, null));

        }// No empty segment and no path traversal.

    }

}
