using AutoFinance.Broker.InteractiveBrokers;
using AutoFinance.Broker.InteractiveBrokers.Constants;
using AutoFinance.Broker.InteractiveBrokers.Controllers;
using AutoFinance.Broker.InteractiveBrokers.Models;
using FluentAssertions;
using IBApi;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace AutoFinance.Broker.IntegrationTests.InteractiveBrokers.Controllers
{
    public class TwsControllerTests
    {
        [Fact]
        public async Task Should_PlaceBracketOrderWithStopLimit()
        {
            TwsObjectFactory twsObjectFactory = new TwsObjectFactory("localhost", TestConstants.Port, 1);
            ITwsController twsController = twsObjectFactory.TwsController;

            await twsController.EnsureConnectedAsync();

            Contract contract = new Contract
            {
                SecType = TwsContractSecType.Stock,
                Symbol = "MSFT",
                Exchange = TwsExchange.Smart,
                PrimaryExch = TwsExchange.Island,
                Currency = TwsCurrency.Usd,
            };

            bool placed = await twsController.PlaceBracketOrder(contract, TwsOrderActions.Buy, 1, 10, 1000, 1, 0.9);

            placed.Should().BeTrue();

            await twsController.DisconnectAsync();
        }

        [Fact]
        public async Task Should_PlaceBracketOrderWithStopLimit_ForGrwgContract()
        {
            TwsObjectFactory twsObjectFactory = new TwsObjectFactory("localhost", TestConstants.Port, 1);
            ITwsController twsController = twsObjectFactory.TwsController;

            await twsController.EnsureConnectedAsync();

            var orderId = await twsController.GetNextValidIdAsync();
            var orderId2 = await twsController.GetNextValidIdAsync();

            Contract contract = new Contract
            {
                SecType = TwsContractSecType.Stock,
                Symbol = "GRWG",
                Exchange = TwsExchange.Smart,
                PrimaryExch = TwsExchange.Island,
                Currency = TwsCurrency.Usd,
            };

            //Order order = new Order
            //{
            //    Action = "BUY",
            //    OrderType = "MKT",
            //    TotalQuantity = 1
            //};

            string group = Guid.NewGuid().ToString();

            Order order = new Order()
            {
                Action = "SELL",
                OrderType = TwsOrderType.Limit,
                TotalQuantity = 200,
                LmtPrice = 10,
                Tif = TwsTimeInForce.GoodTillClose,
                OcaType = (int)TwsOcaType.CancelAllRemainingOrdersWithBlock,
                OcaGroup = group,
                Transmit = true,
            };

            Order order2 = new Order()
            {
                Action = "SELL",
                OrderType = TwsOrderType.StopLimit,
                TotalQuantity = 200,
                AuxPrice = 4,
                LmtPrice = 3.9,
                Tif = TwsTimeInForce.GoodTillClose,
                OcaType = (int)TwsOcaType.CancelAllRemainingOrdersWithBlock,
                OcaGroup = group,
                Transmit = true,
            };

            bool placed = await twsController.PlaceOrderAsync(orderId, contract, order);
            bool placed2 = await twsController.PlaceOrderAsync(orderId2, contract, order2);

            placed.Should().BeTrue();

            await twsController.DisconnectAsync();
        }

        [Fact]
        public async Task Should_PlaceBracketForExistingPosition()
        {
            TwsObjectFactory twsObjectFactory = new TwsObjectFactory("localhost", TestConstants.Port, 1);
            ITwsController twsController = twsObjectFactory.TwsController;

            await twsController.EnsureConnectedAsync();

            bool success = await twsController.PlaceBracketForExistingPosition("FOSL", "SMART", 2, 5, 5.1);

            success.Should().BeTrue();

            await twsController.DisconnectAsync();
        }

        [Fact]
        public async Task Should_CancelAllOrders()
        {
            TwsObjectFactory twsObjectFactory = new TwsObjectFactory("localhost", TestConstants.Port, 1);
            ITwsController twsController = twsObjectFactory.TwsController;

            await twsController.EnsureConnectedAsync();

            bool success = await twsController.CancelAllOrders();

            success.Should().BeTrue();

            await twsController.DisconnectAsync();
        }

        /// <summary>
        /// Places a vertical credit spread (a bear call spread) as a single native combo order.
        /// TWS links both legs into one trade.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Fact]
        public async Task Should_PlaceOptionComboOrder_BearCallSpread()
        {
            TwsObjectFactory twsObjectFactory = new TwsObjectFactory("localhost", TestConstants.Port, 1);
            ITwsController twsController = twsObjectFactory.TwsController;

            await twsController.EnsureConnectedAsync();

            // Find a valid expiry from the option chain first
            var underlyingContract = new Contract
            {
                SecType = TwsContractSecType.Stock,
                Symbol = "MSFT",
                Exchange = TwsExchange.Smart,
                Currency = TwsCurrency.Usd,
            };
            var underlyingDetails = await twsController.GetContractAsync(underlyingContract);
            var optionParameters = await twsController.RequestSecurityDefinitionOptionParameters("MSFT", string.Empty, TwsContractSecType.Stock, underlyingDetails.First().Contract.ConId);
            var smartParameters = optionParameters.First(p => p.Exchange == TwsExchange.Smart);
            string expiry = smartParameters.Expirations.OrderBy(e => e).First();
            var strikes = smartParameters.Strikes.OrderBy(s => s).ToList();
            double shortStrike = strikes[strikes.Count / 2];
            double longStrike = strikes[(strikes.Count / 2) + 1];

            // Sell the lower strike call, buy the higher strike call
            // TradingClass is set to the underlying symbol to disambiguate from adjusted
            // (non-standard) option listings, e.g. "2MSFT", that can share the same expiry/strike/right.
            var legs = new List<OptionComboLeg>
            {
                new OptionComboLeg(TwsOrderActions.Sell, 1, expiry, shortStrike, TwsOptionRight.Call) { TradingClass = "MSFT" },
                new OptionComboLeg(TwsOrderActions.Buy, 1, expiry, longStrike, TwsOptionRight.Call) { TradingClass = "MSFT" },
            };

            // Buy 2 spreads for a credit of at least 0.05 per spread (negative price = credit)
            Order order = new Order
            {
                Action = TwsOrderActions.Buy,
                OrderType = TwsOrderType.Limit,
                TotalQuantity = 2,
                LmtPrice = -0.05,
                Tif = TwsTimeInForce.Day,
            };

            bool placed = await twsController.PlaceOptionComboOrderAsync("MSFT", legs, order);

            placed.Should().BeTrue();

            await twsController.DisconnectAsync();
        }

        /// <summary>
        /// Places a vertical credit spread (a bear call spread) as a single native combo order
        /// with Transmit = false, so the order is staged in TWS but not sent to the exchange.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Fact]
        public async Task Should_PlaceOptionComboOrder_BearCallSpread_NoTransmit()
        {
            TwsObjectFactory twsObjectFactory = new TwsObjectFactory("localhost", TestConstants.Port, 1);
            ITwsController twsController = twsObjectFactory.TwsController;

            await twsController.EnsureConnectedAsync();

            // Find a valid expiry from the option chain first
            var underlyingContract = new Contract
            {
                SecType = TwsContractSecType.Stock,
                Symbol = "MSFT",
                Exchange = TwsExchange.Smart,
                Currency = TwsCurrency.Usd,
            };
            var underlyingDetails = await twsController.GetContractAsync(underlyingContract);
            var optionParameters = await twsController.RequestSecurityDefinitionOptionParameters("MSFT", string.Empty, TwsContractSecType.Stock, underlyingDetails.First().Contract.ConId);
            var smartParameters = optionParameters.First(p => p.Exchange == TwsExchange.Smart);
            string expiry = smartParameters.Expirations.OrderBy(e => e).First();
            var strikes = smartParameters.Strikes.OrderBy(s => s).ToList();
            double shortStrike = strikes[strikes.Count / 2];
            double longStrike = strikes[(strikes.Count / 2) + 1];

            // Sell the lower strike call, buy the higher strike call
            var legs = new List<OptionComboLeg>
            {
                new OptionComboLeg(TwsOrderActions.Sell, 1, expiry, shortStrike, TwsOptionRight.Call) { TradingClass = "MSFT" },
                new OptionComboLeg(TwsOrderActions.Buy, 1, expiry, longStrike, TwsOptionRight.Call) { TradingClass = "MSFT" },
            };

            // Buy 2 spreads for a credit of at least 0.05 per spread (negative price = credit), but don't transmit
            Order order = new Order
            {
                Action = TwsOrderActions.Buy,
                OrderType = TwsOrderType.Limit,
                TotalQuantity = 2,
                LmtPrice = -0.05,
                Tif = TwsTimeInForce.Day,
                Transmit = false,
            };

            bool placed = await twsController.PlaceOptionComboOrderAsync("MSFT", legs, order);

            placed.Should().BeTrue();

            await twsController.DisconnectAsync();
        }
    }
}
