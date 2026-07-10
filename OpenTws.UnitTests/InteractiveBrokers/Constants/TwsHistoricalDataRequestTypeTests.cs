using OpenTws.InteractiveBrokers.Constants;
using FluentAssertions;
using Xunit;

namespace OpenTws.UnitTests.InteractiveBrokers.Constants
{
    public class TwsHistoricalDataRequestTypeTests
    {
        [Fact]
        public void Test()
        {
            TwsHistoricalDataRequestType.Bid.ToTwsParameter().Should().Be("BID");
        }
    }
}
