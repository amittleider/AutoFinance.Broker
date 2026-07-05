namespace AutoFinance.Broker.UnitTests.InteractiveBrokers.Controllers
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using AutoFinance.Broker.InteractiveBrokers.Constants;
    using AutoFinance.Broker.InteractiveBrokers.Controllers;
    using AutoFinance.Broker.InteractiveBrokers.EventArgs;
    using AutoFinance.Broker.InteractiveBrokers.Exceptions;
    using AutoFinance.Broker.InteractiveBrokers.Wrappers;
    using FluentAssertions;
    using IBApi;
    using Moq;
    using Xunit;

    public class TwsControllerBaseTests
    {
        [Fact]
        public async Task GetMarketDataSnapshotAsync_Should_AccumulateTicksUntilSnapshotEnd()
        {
            // Setup
            Contract contract = new Contract()
            {
                SecType = TwsContractSecType.Stock,
                Symbol = "MSFT",
                Exchange = TwsExchange.Smart,
            };

            var mockSocket = new Mock<ITwsClientSocket>();
            var callbackHandler = new TwsCallbackHandler();
            var controller = new TwsControllerBase(mockSocket.Object, callbackHandler, "localhost", 7777, 1);

            mockSocket
                .Setup(m => m.RequestMarketData(It.IsAny<int>(), contract, It.IsAny<string>(), true, false, It.IsAny<List<TagValue>>()))
                .Callback<int, Contract, string, bool, bool, List<TagValue>>((tickerId, c, g, s, r, o) =>
                {
                    // Simulate the TWS callbacks for a snapshot request
                    callbackHandler.tickPrice(tickerId, 1, 415.15, new TickAttrib());
                    callbackHandler.tickPrice(tickerId, 2, 415.32, new TickAttrib());
                    callbackHandler.tickPrice(tickerId, 4, 415.20, new TickAttrib());
                    callbackHandler.tickPrice(tickerId, 9, 412.87, new TickAttrib());
                    callbackHandler.tickSize(tickerId, 0, 4);
                    callbackHandler.tickSize(tickerId, 3, 7);
                    callbackHandler.tickSize(tickerId, 8, 12345);
                    callbackHandler.tickPrice(tickerId, 6, -1, new TickAttrib()); // -1 means unavailable and should be ignored
                    callbackHandler.tickSnapshotEnd(tickerId);
                });

            // Call
            var snapshot = await controller.GetMarketDataSnapshotAsync(contract);

            // Assert
            snapshot.IsComplete.Should().BeTrue();
            snapshot.BidPrice.Should().Be(415.15);
            snapshot.AskPrice.Should().Be(415.32);
            snapshot.LastPrice.Should().Be(415.20);
            snapshot.ClosePrice.Should().Be(412.87);
            snapshot.BidSize.Should().Be(4);
            snapshot.AskSize.Should().Be(7);
            snapshot.Volume.Should().Be(12345);
            snapshot.HighPrice.Should().BeNull();
        }

        [Fact]
        public async Task GetMarketDataSnapshotAsync_Should_MapDelayedTicksAndIgnoreInformationalErrors()
        {
            // Setup
            Contract contract = new Contract()
            {
                SecType = TwsContractSecType.Option,
                Symbol = "AAPL",
                Exchange = TwsExchange.Smart,
            };

            var mockSocket = new Mock<ITwsClientSocket>();
            var callbackHandler = new TwsCallbackHandler();
            var controller = new TwsControllerBase(mockSocket.Object, callbackHandler, "localhost", 7777, 1);

            mockSocket
                .Setup(m => m.RequestMarketData(It.IsAny<int>(), contract, It.IsAny<string>(), true, false, It.IsAny<List<TagValue>>()))
                .Callback<int, Contract, string, bool, bool, List<TagValue>>((tickerId, c, g, s, r, o) =>
                {
                    // TWS sends this informational error when serving delayed data. It should not fail the request.
                    callbackHandler.error(tickerId, 10167, "Requested market data is not subscribed. Displaying delayed market data.");

                    // Delayed tick types map onto the same properties as live ones
                    callbackHandler.tickPrice(tickerId, 66, 5.25, new TickAttrib());
                    callbackHandler.tickPrice(tickerId, 67, 5.45, new TickAttrib());
                    callbackHandler.tickOptionComputation(tickerId, 83, 0.35, 0.55, 5.35, 0.0, 0.02, 0.11, -0.05, 210.55);
                    callbackHandler.tickSnapshotEnd(tickerId);
                });

            // Call
            var snapshot = await controller.GetMarketDataSnapshotAsync(contract);

            // Assert
            snapshot.IsComplete.Should().BeTrue();
            snapshot.BidPrice.Should().Be(5.25);
            snapshot.AskPrice.Should().Be(5.45);
            snapshot.ModelGreeks.Should().NotBeNull();
            snapshot.ModelGreeks.ImpliedVolatility.Should().Be(0.35);
            snapshot.ModelGreeks.Delta.Should().Be(0.55);
            snapshot.ModelGreeks.OptionPrice.Should().Be(5.35);
            snapshot.ModelGreeks.Gamma.Should().Be(0.02);
            snapshot.ModelGreeks.Vega.Should().Be(0.11);
            snapshot.ModelGreeks.Theta.Should().Be(-0.05);
            snapshot.ModelGreeks.UnderlyingPrice.Should().Be(210.55);
        }

        [Fact]
        public async Task GetMarketDataSnapshotAsync_Should_ThrowOnFatalError()
        {
            // Setup
            Contract contract = new Contract()
            {
                SecType = TwsContractSecType.Stock,
                Symbol = "BOGUS",
                Exchange = TwsExchange.Smart,
            };

            var mockSocket = new Mock<ITwsClientSocket>();
            var callbackHandler = new TwsCallbackHandler();
            var controller = new TwsControllerBase(mockSocket.Object, callbackHandler, "localhost", 7777, 1);

            mockSocket
                .Setup(m => m.RequestMarketData(It.IsAny<int>(), contract, It.IsAny<string>(), true, false, It.IsAny<List<TagValue>>()))
                .Callback<int, Contract, string, bool, bool, List<TagValue>>((tickerId, c, g, s, r, o) =>
                {
                    callbackHandler.error(tickerId, 200, "No security definition has been found for the request");
                });

            // Call + Assert
            await Assert.ThrowsAsync<TwsException>(() => controller.GetMarketDataSnapshotAsync(contract));
        }

        [Fact]
        public async Task GetMarketDataSnapshotAsync_Should_ReturnPartialSnapshotOnTimeout()
        {
            // Setup
            Contract contract = new Contract()
            {
                SecType = TwsContractSecType.Stock,
                Symbol = "MSFT",
                Exchange = TwsExchange.Smart,
            };

            var mockSocket = new Mock<ITwsClientSocket>();
            var callbackHandler = new TwsCallbackHandler();
            var controller = new TwsControllerBase(mockSocket.Object, callbackHandler, "localhost", 7777, 1);

            mockSocket
                .Setup(m => m.RequestMarketData(It.IsAny<int>(), contract, It.IsAny<string>(), true, false, It.IsAny<List<TagValue>>()))
                .Callback<int, Contract, string, bool, bool, List<TagValue>>((tickerId, c, g, s, r, o) =>
                {
                    // Only some data arrives and tickSnapshotEnd never fires
                    callbackHandler.tickPrice(tickerId, 1, 415.15, new TickAttrib());
                });

            var tokenSource = new CancellationTokenSource(250);

            // Call
            var snapshot = await controller.GetMarketDataSnapshotAsync(contract, string.Empty, false, null, tokenSource.Token);

            // Assert
            snapshot.IsComplete.Should().BeFalse();
            snapshot.BidPrice.Should().Be(415.15);
        }

        [Fact]
        public async Task GetMarketDataSnapshotAsync_Should_CancelWhenNoDataArrives()
        {
            // Setup
            Contract contract = new Contract()
            {
                SecType = TwsContractSecType.Stock,
                Symbol = "MSFT",
                Exchange = TwsExchange.Smart,
            };

            var mockSocket = new Mock<ITwsClientSocket>();
            var callbackHandler = new TwsCallbackHandler();
            var controller = new TwsControllerBase(mockSocket.Object, callbackHandler, "localhost", 7777, 1);

            var tokenSource = new CancellationTokenSource(250);

            // Call + Assert
            await Assert.ThrowsAsync<TaskCanceledException>(
                () => controller.GetMarketDataSnapshotAsync(contract, string.Empty, false, null, tokenSource.Token));
        }

        [Fact]
        public void TickOptionComputationEventArgs_Should_AssignAllFields()
        {
            // The constructor previously discarded everything except TickerId and Field,
            // which made option greeks unusable. This is a regression test for that fix.
            var args = new TickOptionComputationEventArgs(7, 13, 0.3, 0.5, 4.2, 0.1, 0.02, 0.12, -0.04, 199.5);

            args.TickerId.Should().Be(7);
            args.Field.Should().Be(13);
            args.ImpliedVolatility.Should().Be(0.3);
            args.Delta.Should().Be(0.5);
            args.OptPrice.Should().Be(4.2);
            args.PwDividend.Should().Be(0.1);
            args.Gamma.Should().Be(0.02);
            args.Vega.Should().Be(0.12);
            args.Theta.Should().Be(-0.04);
            args.UndPrice.Should().Be(199.5);
        }
    }
}
