namespace AutoFinance.Broker.UnitTests.InteractiveBrokers.Controllers
{
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using AutoFinance.Broker.InteractiveBrokers.Constants;
    using AutoFinance.Broker.InteractiveBrokers.Controllers;
    using AutoFinance.Broker.InteractiveBrokers.EventArgs;
    using AutoFinance.Broker.InteractiveBrokers.Exceptions;
    using AutoFinance.Broker.InteractiveBrokers.Models;
    using AutoFinance.Broker.InteractiveBrokers.Wrappers;
    using FluentAssertions;
    using IBApi;
    using Moq;
    using Xunit;

    public class TwsControllerTests
    {
        [Fact]
        public void Should_PlaceSimpleBracketOrder()
        {
            // Setup

            // Initialize the contract to trade
            Contract contract = new Contract();
            contract.SecType = TwsContractSecType.Stock;
            contract.Symbol = "MSFT";
            contract.Exchange = TwsExchange.Smart;
            contract.PrimaryExch = TwsExchange.Island;

            // Initialize the expected orders to be placed
            Order entryOrder = new Order()
            {
                Action = TwsOrderActions.Buy,
                OrderType = TwsOrderType.PegToMarket,
                TotalQuantity = 100,
                Transmit = false,
                Tif = "GTC",
                PermId = 234234, // Set a random perm id unique per order, it's only for the unit test - normally TWS sets this value
            };

            Order takeProfit = new Order()
            {
                Action = TwsOrderActions.Sell,
                OrderType = TwsOrderType.Limit,
                TotalQuantity = 100,
                LmtPrice = 190,
                ParentId = 1,
                Transmit = false,
                Tif = "GTC",
                PermId = 52345,
            };

            Order stopLoss = new Order()
            {
                Action = TwsOrderActions.Sell,
                OrderType = TwsOrderType.StopLoss,
                TotalQuantity = 100,
                AuxPrice = 150,
                ParentId = 1,
                Transmit = true,
                Tif = "GTC",
                PermId = 615,
            };

            // Initialize the controllers
            Mock<ITwsControllerBase> mockControllerBase = new Mock<ITwsControllerBase>();
            mockControllerBase.SetupSequence(mock => mock.GetNextValidIdAsync())
                .ReturnsAsync(1)
                .ReturnsAsync(2)
                .ReturnsAsync(3);

            mockControllerBase.Setup(mock => mock.PlaceOrderAsync(1, contract, entryOrder)).ReturnsAsync(true);
            mockControllerBase.Setup(mock => mock.PlaceOrderAsync(2, contract, takeProfit)).ReturnsAsync(true);
            mockControllerBase.Setup(mock => mock.PlaceOrderAsync(3, contract, stopLoss)).ReturnsAsync(true);
            mockControllerBase.Setup(mock => mock.EnsureConnectedAsync()).Returns(Task.CompletedTask);

            // Initialize the order details
            string entryAction = TwsOrderActions.Buy;
            double quantity = 100;
            double takePrice = 190;
            double stopPrice = 150;

            var twsController = new TwsController(mockControllerBase.Object);

            // Call
            bool orderAck = twsController.PlaceBracketOrder(contract, entryAction, quantity, takePrice, stopPrice).ConfigureAwait(false).GetAwaiter().GetResult();

            // Asssert
            orderAck.Should().BeTrue();

            mockControllerBase.VerifyAll();
        }

        /// <summary>
        /// Test that contract details are correctly returned from the ContractDetailsController.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Fact]
        public async Task ContractDetailsController_Should_ReturnValidContractAsync_UnderNormalCircumstances()
        {
            // Setup
            // Define the contract input to the contract details controller
            Contract contract = new Contract();
            contract.SecType = TwsContractSecType.Future;
            contract.Symbol = TwsSymbol.Dax;
            contract.Exchange = TwsExchange.Dtb;
            contract.Currency = TwsCurrency.Eur;
            contract.Multiplier = "25";
            contract.LastTradeDateOrContractMonth = "201806";

            // The following ContractDetails is the output of the call.
            ContractDetails expectedContractDetails = new ContractDetails();

            // Use a real callback handler and echo back whatever request Id the controller
            // generated. The request Id comes from a process-wide static counter, so the test
            // must not assume a fixed value for it (doing so made this test order-dependent).
            var callbackHandler = new TwsCallbackHandler();

            Mock<ITwsClientSocket> mockTwsClientSocket = new Mock<ITwsClientSocket>();
            mockTwsClientSocket.Setup(mock => mock.ReqContractDetails(It.IsAny<int>(), contract)).Callback<int, Contract>(
                (requestId, requestedContract) =>
                {
                    callbackHandler.contractDetails(requestId, expectedContractDetails);
                    callbackHandler.contractDetailsEnd(requestId);
                });

            TwsControllerBase contractDetailsController = new TwsControllerBase(mockTwsClientSocket.Object, callbackHandler, "mock", 0, 0);

            // Call
            List<ContractDetails> actualContractDetails = await contractDetailsController.GetContractAsync(contract);

            // Assert
            actualContractDetails[0].Should().Be(expectedContractDetails);
        }

        /// <summary>
        /// Test that an order is placed and acknowledged through the TWS openOrder callback.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Fact]
        public async Task OrderPlacementController_Should_PlaceOrdersSuccessfully()
        {
            // Setup
            // Define the contract and order to place
            Contract contract = new Contract();
            contract.SecType = TwsContractSecType.Stock;
            contract.Symbol = "MSFT";
            contract.Exchange = TwsExchange.Smart;
            contract.PrimaryExch = TwsExchange.Island;

            Order order = new Order()
            {
                Action = TwsOrderActions.Buy,
                OrderType = TwsOrderType.Limit,
                TotalQuantity = 1,
                LmtPrice = 100,
            };

            // The order Id is supplied by the caller (not the static request counter), so this test
            // is deterministic regardless of how many other tests ran before it.
            int orderId = 1;

            var callbackHandler = new TwsCallbackHandler();

            // Simulate TWS acknowledging the order by raising an openOrder callback in the Submitted state.
            Mock<ITwsClientSocket> mockTwsClientSocket = new Mock<ITwsClientSocket>();
            mockTwsClientSocket.Setup(mock => mock.PlaceOrder(orderId, contract, order)).Callback<int, Contract, Order>(
                (placedOrderId, placedContract, placedOrder) =>
                {
                    callbackHandler.openOrder(placedOrderId, placedContract, placedOrder, new OrderState() { Status = TwsOrderStatus.Submitted });
                });

            TwsControllerBase orderPlacementController = new TwsControllerBase(mockTwsClientSocket.Object, callbackHandler, "mock", 0, 0);

            // Call
            bool orderAck = await orderPlacementController.PlaceOrderAsync(orderId, contract, order);

            // Assert
            orderAck.Should().BeTrue();
            mockTwsClientSocket.VerifyAll();
        }

        [Fact]
        public async Task Should_CreateOptionComboContract()
        {
            // Setup
            // A bear call spread: sell the 30 call, buy the 35 call, same expiry
            var legs = new List<OptionComboLeg>()
            {
                new OptionComboLeg(TwsOrderActions.Sell, 1, "20260821", 30, TwsOptionRight.Call),
                new OptionComboLeg(TwsOrderActions.Buy, 1, "20260821", 35, TwsOptionRight.Call),
            };

            Mock<ITwsControllerBase> mockControllerBase = new Mock<ITwsControllerBase>();
            mockControllerBase.Setup(mock => mock.EnsureConnectedAsync()).Returns(Task.CompletedTask);
            mockControllerBase
                .Setup(mock => mock.GetContractAsync(It.Is<Contract>(c => c.Strike == 30)))
                .ReturnsAsync(new List<ContractDetails>() { new ContractDetails() { Contract = new Contract() { ConId = 1001 } } });
            mockControllerBase
                .Setup(mock => mock.GetContractAsync(It.Is<Contract>(c => c.Strike == 35)))
                .ReturnsAsync(new List<ContractDetails>() { new ContractDetails() { Contract = new Contract() { ConId = 1002 } } });

            var twsController = new TwsController(mockControllerBase.Object);

            // Call
            Contract comboContract = await twsController.CreateOptionComboContractAsync("INVH", legs);

            // Assert
            comboContract.SecType.Should().Be(TwsContractSecType.Combo);
            comboContract.Symbol.Should().Be("INVH");
            comboContract.Exchange.Should().Be(TwsExchange.Smart);
            comboContract.Currency.Should().Be(TwsCurrency.Usd);
            comboContract.ComboLegs.Should().HaveCount(2);
            comboContract.ComboLegs[0].ConId.Should().Be(1001);
            comboContract.ComboLegs[0].Action.Should().Be(TwsOrderActions.Sell);
            comboContract.ComboLegs[0].Ratio.Should().Be(1);
            comboContract.ComboLegs[0].Exchange.Should().Be(TwsExchange.Smart);
            comboContract.ComboLegs[1].ConId.Should().Be(1002);
            comboContract.ComboLegs[1].Action.Should().Be(TwsOrderActions.Buy);
            comboContract.ComboLegs[1].Ratio.Should().Be(1);

            // The leg contract requests should have been fully specified option contracts
            mockControllerBase.Verify(mock => mock.GetContractAsync(It.Is<Contract>(c =>
                c.SecType == TwsContractSecType.Option &&
                c.Symbol == "INVH" &&
                c.LastTradeDateOrContractMonth == "20260821" &&
                c.Right == TwsOptionRight.Call &&
                c.Strike == 30)));
        }

        [Fact]
        public async Task Should_PlaceOptionComboOrder()
        {
            // Setup
            // A put broken wing butterfly: buy the low put, sell 2x the body, buy the high put
            var legs = new List<OptionComboLeg>()
            {
                new OptionComboLeg(TwsOrderActions.Buy, 1, "20260918", 710, TwsOptionRight.Put),
                new OptionComboLeg(TwsOrderActions.Sell, 2, "20260918", 725, TwsOptionRight.Put),
                new OptionComboLeg(TwsOrderActions.Buy, 1, "20260918", 730, TwsOptionRight.Put),
            };

            Order order = new Order()
            {
                Action = TwsOrderActions.Buy,
                OrderType = TwsOrderType.Limit,
                TotalQuantity = 3,
                LmtPrice = -0.49, // Negative limit price to receive a credit
            };

            Mock<ITwsControllerBase> mockControllerBase = new Mock<ITwsControllerBase>();
            mockControllerBase.Setup(mock => mock.EnsureConnectedAsync()).Returns(Task.CompletedTask);
            mockControllerBase
                .Setup(mock => mock.GetContractAsync(It.Is<Contract>(c => c.Strike == 710)))
                .ReturnsAsync(new List<ContractDetails>() { new ContractDetails() { Contract = new Contract() { ConId = 2001 } } });
            mockControllerBase
                .Setup(mock => mock.GetContractAsync(It.Is<Contract>(c => c.Strike == 725)))
                .ReturnsAsync(new List<ContractDetails>() { new ContractDetails() { Contract = new Contract() { ConId = 2002 } } });
            mockControllerBase
                .Setup(mock => mock.GetContractAsync(It.Is<Contract>(c => c.Strike == 730)))
                .ReturnsAsync(new List<ContractDetails>() { new ContractDetails() { Contract = new Contract() { ConId = 2003 } } });
            mockControllerBase.Setup(mock => mock.GetNextValidIdAsync()).ReturnsAsync(1);

            Contract placedContract = null;
            mockControllerBase
                .Setup(mock => mock.PlaceOrderAsync(1, It.IsAny<Contract>(), order))
                .Callback<int, Contract, Order>((id, contract, o) => placedContract = contract)
                .ReturnsAsync(true);

            var twsController = new TwsController(mockControllerBase.Object);

            // Call
            bool orderAck = await twsController.PlaceOptionComboOrderAsync("SPY", legs, order);

            // Assert
            orderAck.Should().BeTrue();
            placedContract.Should().NotBeNull();
            placedContract.SecType.Should().Be(TwsContractSecType.Combo);
            placedContract.ComboLegs.Should().HaveCount(3);
            placedContract.ComboLegs[0].ConId.Should().Be(2001);
            placedContract.ComboLegs[1].ConId.Should().Be(2002);
            placedContract.ComboLegs[1].Ratio.Should().Be(2);
            placedContract.ComboLegs[2].ConId.Should().Be(2003);
        }

        [Fact]
        public async Task CreateOptionComboContract_Should_Throw_WhenLegContractNotFound()
        {
            // Setup
            var legs = new List<OptionComboLeg>()
            {
                new OptionComboLeg(TwsOrderActions.Sell, 1, "20260821", 30, TwsOptionRight.Call),
            };

            Mock<ITwsControllerBase> mockControllerBase = new Mock<ITwsControllerBase>();
            mockControllerBase.Setup(mock => mock.EnsureConnectedAsync()).Returns(Task.CompletedTask);
            mockControllerBase
                .Setup(mock => mock.GetContractAsync(It.IsAny<Contract>()))
                .ReturnsAsync(new List<ContractDetails>());

            var twsController = new TwsController(mockControllerBase.Object);

            // Call + Assert
            await Assert.ThrowsAsync<TwsException>(() => twsController.CreateOptionComboContractAsync("INVH", legs));
        }

        [Fact]
        public async Task CreateOptionComboContract_Should_Throw_WhenLegContractIsAmbiguous()
        {
            // Setup
            var legs = new List<OptionComboLeg>()
            {
                new OptionComboLeg(TwsOrderActions.Sell, 1, "20260821", 30, TwsOptionRight.Call),
            };

            Mock<ITwsControllerBase> mockControllerBase = new Mock<ITwsControllerBase>();
            mockControllerBase.Setup(mock => mock.EnsureConnectedAsync()).Returns(Task.CompletedTask);
            mockControllerBase
                .Setup(mock => mock.GetContractAsync(It.IsAny<Contract>()))
                .ReturnsAsync(new List<ContractDetails>()
                {
                    new ContractDetails() { Contract = new Contract() { ConId = 1001, TradingClass = "SPY" } },
                    new ContractDetails() { Contract = new Contract() { ConId = 1002, TradingClass = "SPYW" } },
                });

            var twsController = new TwsController(mockControllerBase.Object);

            // Call + Assert
            await Assert.ThrowsAsync<TwsException>(() => twsController.CreateOptionComboContractAsync("SPY", legs));
        }

        [Fact]
        public async Task PlaceBracketForExisting_WithLongPos_Should_PlaceBuyBracket()
        {
            // Setup

            // Initialize the contract to trade
            Contract contract = new Contract();
            contract.SecType = TwsContractSecType.Stock;
            contract.Symbol = "MSFT";
            contract.Exchange = TwsExchange.Smart;
            contract.PrimaryExch = TwsExchange.Island;

            // Initialize the controllers
            Mock<ITwsControllerBase> mockControllerBase = new Mock<ITwsControllerBase>();
            mockControllerBase.SetupSequence(mock => mock.GetNextValidIdAsync())
                .ReturnsAsync(1)
                .ReturnsAsync(2);

            var expectedTakeProfit = It.Is<Order>(o => o.TotalQuantity == 900 &&
                o.Action == TwsOrderActions.Sell &&
                o.OrderType == TwsOrderType.StopLimit &&
                o.LmtPrice == 100 &&
                o.OcaType == (int)TwsOcaType.CancelAllRemainingOrdersWithBlock);
            var expectedStopLoss = It.Is<Order>(
                o => o.TotalQuantity == 900 && 
                o.Action == TwsOrderActions.Sell && 
                o.OrderType == TwsOrderType.StopLimit &&
                o.AuxPrice == 49 &&
                o.LmtPrice == 50 &&
                o.OcaGroup == expectedTakeProfit.OcaGroup &&
                o.OcaType == (int)TwsOcaType.CancelAllRemainingOrdersWithBlock);

            mockControllerBase.Setup(mock => mock.PlaceOrderAsync(1, contract, It.IsAny<Order>())).ReturnsAsync(true);
            mockControllerBase.Setup(mock => mock.PlaceOrderAsync(2, contract, It.IsAny<Order>())).ReturnsAsync(true);
            mockControllerBase.Setup(mock => mock.EnsureConnectedAsync()).Returns(Task.CompletedTask);

            List<OpenOrderEventArgs> openOrders = new List<OpenOrderEventArgs>();
            mockControllerBase.Setup(mock => mock.RequestOpenOrders()).ReturnsAsync(openOrders);

            List<PositionStatusEventArgs> positions = new List<PositionStatusEventArgs>();
            positions.Add(new PositionStatusEventArgs("acct", contract, 900, 75));

            mockControllerBase.Setup(mock => mock.RequestPositions()).ReturnsAsync(positions);

            // Initialize the order details
            var twsController = new TwsController(mockControllerBase.Object);

            // Call
            bool orderAck = await twsController.PlaceBracketForExistingPosition("MSFT", "SMART", 100, 50, 49);

            // Asssert
            orderAck.Should().BeTrue();

            mockControllerBase.VerifyAll();
        }
    }
}
