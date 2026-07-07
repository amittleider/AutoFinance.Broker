// Licensed under the Apache License, Version 2.0.

namespace AutoFinance.Broker.InteractiveBrokers.Controllers
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using AutoFinance.Broker.InteractiveBrokers.Constants;
    using AutoFinance.Broker.InteractiveBrokers.EventArgs;
    using AutoFinance.Broker.InteractiveBrokers.Exceptions;
    using AutoFinance.Broker.InteractiveBrokers.Models;
    using AutoFinance.Broker.InteractiveBrokers.Wrappers;
    using IBApi;

    /// <summary>
    /// A top level controller which interacts with the base controller to do useful things
    /// </summary>
    public class TwsController : ITwsController
    {
        private ITwsControllerBase twsControllerBase;

        /// <summary>
        /// Initializes a new instance of the <see cref="TwsController"/> class.
        /// </summary>
        /// <param name="twsControllerBase">The base controller</param>
        public TwsController(ITwsControllerBase twsControllerBase)
        {
            this.twsControllerBase = twsControllerBase;
        }

        /// <summary>
        /// Gets a value indicating whether is the client connected to tws
        /// </summary>
        public bool Connected => this.twsControllerBase.Connected;

        /// <summary>
        /// Place a bracket order on TWS.
        /// The entry is a REL order (Market Peg), exits are stop loss and limit orders at the specified prices.
        /// </summary>
        /// <param name="contract">The contract to trade</param>
        /// <param name="entryAction">The entry action -- buy, sell, sshort</param>
        /// <param name="quantity">The quantity</param>
        /// <param name="takePrice">The take price</param>
        /// <param name="stopPrice">The stop price</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task<bool> PlaceBracketOrder(Contract contract, string entryAction, double quantity, double takePrice, double stopPrice)
        {
            await this.EnsureConnectedAsync();

            // Generate the order IDs
            int entryOrderId = await this.GetNextValidIdAsync();
            var takeProfitOrderId = await this.GetNextValidIdAsync();
            var stopOrderId = await this.GetNextValidIdAsync();

            // Initialize the order
            Order entryOrder = new Order()
            {
                Action = entryAction,
                OrderType = TwsOrderType.PegToMarket,
                TotalQuantity = quantity,
                Tif = TwsTimeInForce.GoodTillClose,
                Transmit = false,
            };

            Order takeProfit = new Order()
            {
                Action = TwsOrderActions.Reverse(entryAction),
                OrderType = TwsOrderType.Limit,
                TotalQuantity = quantity,
                LmtPrice = takePrice,
                ParentId = entryOrderId,
                Tif = TwsTimeInForce.GoodTillClose,
                Transmit = false,
            };

            Order stopLoss = new Order()
            {
                Action = TwsOrderActions.Reverse(entryAction),
                OrderType = TwsOrderType.StopLoss,
                TotalQuantity = quantity,
                AuxPrice = stopPrice,
                ParentId = entryOrderId,
                Tif = TwsTimeInForce.GoodTillClose,
                Transmit = true,
            };

            var entryOrderAckTask = this.PlaceOrderAsync(entryOrderId, contract, entryOrder);
            var takeProfitOrderAckTask = this.PlaceOrderAsync(takeProfitOrderId, contract, takeProfit);
            var stopOrderAckTask = this.PlaceOrderAsync(stopOrderId, contract, stopLoss);
            Task.WaitAll(entryOrderAckTask, takeProfitOrderAckTask, stopOrderAckTask);

            return entryOrderAckTask.Result && takeProfitOrderAckTask.Result && stopOrderAckTask.Result;
        }

        /// <summary>
        /// Places a bracket order with a limit order entry
        /// </summary>
        /// <param name="contract">The contract</param>
        /// <param name="entryAction">Buy/sell/ssell</param>
        /// <param name="quantity">The quantity</param>
        /// <param name="entryOrderPrice">The limit order entry price</param>
        /// <param name="takePrice">The take profit price</param>
        /// <param name="stopPrice">The stop loss price</param>
        /// <returns>True if the orders are correctly placed</returns>
        public async Task<bool> PlaceBracketOrder(Contract contract, string entryAction, double quantity, double entryOrderPrice, double takePrice, double stopPrice)
        {
            await this.EnsureConnectedAsync();

            // Generate the order IDs
            int entryOrderId = await this.GetNextValidIdAsync();
            var takeProfitOrderId = await this.GetNextValidIdAsync();
            var stopOrderId = await this.GetNextValidIdAsync();

            // Initialize the order
            Order entryOrder = new Order()
            {
                Action = entryAction,
                OrderType = TwsOrderType.Limit,
                TotalQuantity = quantity,
                LmtPrice = entryOrderPrice,
                Tif = TwsTimeInForce.GoodTillClose,
                Transmit = false,
            };

            Order takeProfit = new Order()
            {
                Action = TwsOrderActions.Reverse(entryAction),
                OrderType = TwsOrderType.Limit,
                TotalQuantity = quantity,
                LmtPrice = takePrice,
                ParentId = entryOrderId,
                Tif = TwsTimeInForce.GoodTillClose,
                Transmit = false,
            };

            Order stopLoss = new Order()
            {
                Action = TwsOrderActions.Reverse(entryAction),
                OrderType = TwsOrderType.StopLoss,
                TotalQuantity = quantity,
                AuxPrice = stopPrice,
                ParentId = entryOrderId,
                Tif = TwsTimeInForce.GoodTillClose,
                Transmit = true,
            };

            var entryOrderAckTask = this.PlaceOrderAsync(entryOrderId, contract, entryOrder);
            var takeProfitOrderAckTask = this.PlaceOrderAsync(takeProfitOrderId, contract, takeProfit);
            var stopOrderAckTask = this.PlaceOrderAsync(stopOrderId, contract, stopLoss);
            Task.WaitAll(entryOrderAckTask, takeProfitOrderAckTask, stopOrderAckTask);

            return entryOrderAckTask.Result && takeProfitOrderAckTask.Result && stopOrderAckTask.Result;
        }

        /// <summary>
        /// Places a bracket order with a limit order entry and stop limit exit
        /// </summary>
        /// <param name="contract">The contract</param>
        /// <param name="entryAction">Buy/sell/ssell</param>
        /// <param name="quantity">The quantity</param>
        /// <param name="entryOrderPrice">The limit order entry price</param>
        /// <param name="takePrice">The take profit price</param>
        /// <param name="stopActivationPrice">The stop loss price</param>
        /// <param name="stopLimitPrice">The price to put the limit after the stop activation price is touched</param>
        /// <returns>True if the orders are correctly placed</returns>
        public async Task<bool> PlaceBracketOrder(Contract contract, string entryAction, double quantity, double entryOrderPrice, double takePrice, double stopActivationPrice, double stopLimitPrice)
        {
            await this.EnsureConnectedAsync();

            // Generate the order IDs
            int entryOrderId = await this.GetNextValidIdAsync();
            var takeProfitOrderId = await this.GetNextValidIdAsync();
            var stopOrderId = await this.GetNextValidIdAsync();

            // Initialize the order
            Order entryOrder = new Order()
            {
                Action = entryAction,
                OrderType = TwsOrderType.Limit,
                TotalQuantity = quantity,
                LmtPrice = entryOrderPrice,
                Tif = TwsTimeInForce.GoodTillClose,
                Transmit = false,
            };

            Order takeProfit = new Order()
            {
                Action = TwsOrderActions.Reverse(entryAction),
                OrderType = TwsOrderType.Limit,
                TotalQuantity = quantity,
                LmtPrice = takePrice,
                ParentId = entryOrderId,
                Tif = TwsTimeInForce.GoodTillClose,
                Transmit = false,
            };

            Order stopLoss = new Order()
            {
                Action = TwsOrderActions.Reverse(entryAction),
                OrderType = TwsOrderType.StopLimit,
                TotalQuantity = quantity,
                AuxPrice = stopActivationPrice,
                LmtPrice = stopLimitPrice,
                ParentId = entryOrderId,
                Tif = TwsTimeInForce.GoodTillClose,
                Transmit = true,
            };

            var entryOrderAckTask = this.PlaceOrderAsync(entryOrderId, contract, entryOrder);
            var takeProfitOrderAckTask = this.PlaceOrderAsync(takeProfitOrderId, contract, takeProfit);
            var stopOrderAckTask = this.PlaceOrderAsync(stopOrderId, contract, stopLoss);
            Task.WaitAll(entryOrderAckTask, takeProfitOrderAckTask, stopOrderAckTask);

            return entryOrderAckTask.Result && takeProfitOrderAckTask.Result && stopOrderAckTask.Result;
        }

        /// <summary>
        /// Places a bracket order for a position that already exists.
        /// Useful to re-set expired GTC brackets.
        /// </summary>
        /// <param name="symbol">The symbol</param>
        /// <param name="exchange">The exchange</param>
        /// <param name="takePrice">The take price</param>
        /// <param name="stopActivationPrice">The stop activation price</param>
        /// <param name="stopLimitPrice">The stop limit price</param>
        /// <returns>True if the order placement succeeded, false otherwise</returns>
        public async Task<bool> PlaceBracketForExistingPosition(string symbol, string exchange, double takePrice, double stopActivationPrice, double stopLimitPrice)
        {
            await this.twsControllerBase.EnsureConnectedAsync();

            // Close any outstanding orders
            var cancellationSuccess = this.CancelOrders(symbol).ConfigureAwait(false).GetAwaiter().GetResult();
            if (!cancellationSuccess)
            {
                return false;
            }

            // Get the number of shares and direction
            var positions = this.twsControllerBase.RequestPositions().ConfigureAwait(false).GetAwaiter().GetResult();

            var position = positions.Where(p => p.Contract.Symbol == symbol && p.Position != 0).FirstOrDefault();

            if (position == null)
            {
                return false;
            }

            // Use a REL order to exit
            string exitOrderDirection = string.Empty;
            if (position.Position > 0)
            {
                exitOrderDirection = TwsOrderActions.Sell;
            }

            if (position.Position < 0)
            {
                exitOrderDirection = TwsOrderActions.Buy;
            }

            int takeProfitOrderId = await this.GetNextValidIdAsync();
            var stopLossOrderId = await this.GetNextValidIdAsync();
            string ocaGroup = Guid.NewGuid().ToString();

            Order order = new Order()
            {
                Action = exitOrderDirection,
                OrderType = TwsOrderType.Limit,
                TotalQuantity = Math.Abs(position.Position),
                LmtPrice = takePrice,
                Tif = TwsTimeInForce.GoodTillClose,
                OcaType = (int)TwsOcaType.CancelAllRemainingOrdersWithBlock,
                OcaGroup = ocaGroup,
                Transmit = true,
            };

            Order order2 = new Order()
            {
                Action = exitOrderDirection,
                OrderType = TwsOrderType.StopLimit,
                TotalQuantity = Math.Abs(position.Position),
                AuxPrice = stopActivationPrice,
                LmtPrice = stopLimitPrice,
                Tif = TwsTimeInForce.GoodTillClose,
                OcaType = (int)TwsOcaType.CancelAllRemainingOrdersWithBlock,
                OcaGroup = ocaGroup,
                Transmit = true,
            };

            position.Contract.Exchange = exchange; // TWS does not save the original traded exchange on the contract.

            var takeProfitTask = this.twsControllerBase.PlaceOrderAsync(takeProfitOrderId, position.Contract, order);
            var stopLossTask = this.twsControllerBase.PlaceOrderAsync(stopLossOrderId, position.Contract, order2);

            Task.WaitAll(takeProfitTask, stopLossTask);

            return takeProfitTask.Result && stopLossTask.Result;
        }

        /// <summary>
        /// Builds a combo (BAG) contract for a multi-leg option strategy, such as a vertical
        /// spread or butterfly. Each leg is resolved to its IB contract Id through a contract
        /// details request so that TWS treats all legs as a single linked combo order.
        /// </summary>
        /// <param name="underlyingSymbol">The symbol of the underlying, for example "SPY"</param>
        /// <param name="legs">The option legs of the combo</param>
        /// <param name="exchange">The exchange to route the combo to</param>
        /// <param name="currency">The currency of the contract</param>
        /// <returns>A combo contract which can be traded with a single order</returns>
        public async Task<Contract> CreateOptionComboContractAsync(
            string underlyingSymbol,
            IEnumerable<OptionComboLeg> legs,
            string exchange = TwsExchange.Smart,
            string currency = TwsCurrency.Usd)
        {
            await this.twsControllerBase.EnsureConnectedAsync();

            var comboLegs = new List<ComboLeg>();
            foreach (var leg in legs)
            {
                Contract legContract = new Contract
                {
                    SecType = TwsContractSecType.Option,
                    Symbol = underlyingSymbol,
                    Exchange = exchange,
                    Currency = currency,
                    LastTradeDateOrContractMonth = leg.LastTradeDateOrContractMonth,
                    Strike = leg.Strike,
                    Right = leg.Right,
                    TradingClass = leg.TradingClass,
                    Multiplier = leg.Multiplier,
                };

                string legDescription = $"{underlyingSymbol} {leg.LastTradeDateOrContractMonth} {leg.Strike} {leg.Right}";

                List<ContractDetails> contractDetails = await this.twsControllerBase.GetContractAsync(legContract);
                var conIds = contractDetails.Select(details => details.Contract.ConId).Distinct().ToList();
                if (conIds.Count == 0)
                {
                    throw new TwsException($"No option contract found for combo leg {legDescription}");
                }

                if (conIds.Count > 1)
                {
                    var tradingClasses = string.Join(", ", contractDetails.Select(details => details.Contract.TradingClass).Distinct());
                    throw new TwsException($"Multiple option contracts found for combo leg {legDescription} (trading classes: {tradingClasses}). Set the TradingClass on the leg to disambiguate.");
                }

                comboLegs.Add(new ComboLeg()
                {
                    ConId = conIds[0],
                    Ratio = leg.Ratio,
                    Action = leg.Action,
                    Exchange = exchange,
                });
            }

            return new Contract()
            {
                SecType = TwsContractSecType.Combo,
                Symbol = underlyingSymbol,
                Exchange = exchange,
                Currency = currency,
                ComboLegs = comboLegs,
            };
        }

        /// <summary>
        /// Places a multi-leg option order (a combo, such as a vertical spread or butterfly)
        /// as a single native TWS order, so that TWS links all the legs into one trade.
        /// For limit orders, the limit price is the net price of the whole combo per unit;
        /// use a negative limit price to receive a net credit.
        /// </summary>
        /// <param name="underlyingSymbol">The symbol of the underlying, for example "SPY"</param>
        /// <param name="legs">The option legs of the combo</param>
        /// <param name="order">The order to place. The order action applies to the combo as defined by the legs.</param>
        /// <param name="exchange">The exchange to route the combo to</param>
        /// <param name="currency">The currency of the contract</param>
        /// <returns>True if the order was acknowledged, false otherwise</returns>
        public async Task<bool> PlaceOptionComboOrderAsync(
            string underlyingSymbol,
            IEnumerable<OptionComboLeg> legs,
            Order order,
            string exchange = TwsExchange.Smart,
            string currency = TwsCurrency.Usd)
        {
            Contract comboContract = await this.CreateOptionComboContractAsync(underlyingSymbol, legs, exchange, currency);
            int orderId = await this.twsControllerBase.GetNextValidIdAsync();
            return await this.twsControllerBase.PlaceOrderAsync(orderId, comboContract, order);
        }

        /// <summary>
        /// Cancels all orders with the given symbol
        /// </summary>
        /// <param name="symbol">The symbol</param>
        /// <returns>True if successful, false otherwise</returns>
        public async Task<bool> CancelOrders(string symbol)
        {
            await this.twsControllerBase.EnsureConnectedAsync();

            var openOrders = await this.twsControllerBase.RequestOpenOrders();
            var openOrdersForSymbol = openOrders.Where(orderEvent => orderEvent.Contract.Symbol == symbol).Select(o => o.OrderId).Distinct().ToList();

            if (openOrdersForSymbol.Count == 0)
            {
                return true;
            }

            bool success = true;
            foreach (var openOrder in openOrdersForSymbol)
            {
                try
                {
                    success &= await this.twsControllerBase.CancelOrderAsync(openOrder);
                }
                catch (TwsException)
                {
                }
            }

            return success;
        }

        /// <summary>
        /// Cancels all orders with the given symbol
        /// </summary>
        /// <returns>True if successful, false otherwise</returns>
        public async Task<bool> CancelAllOrders()
        {
            await this.twsControllerBase.EnsureConnectedAsync();

            var openOrders = await this.twsControllerBase.RequestOpenOrders();

            bool success = true;
            foreach (var openOrder in openOrders)
            {
                try
                {
                    success &= await this.twsControllerBase.CancelOrderAsync(openOrder.OrderId);
                }
                catch (TwsException)
                {
                }
            }

            return success;
        }

        /// <summary>
        /// Liquidates the position with the given symbol to the given exchange
        /// </summary>
        /// <param name="symbol">The symbol</param>
        /// <param name="exchange">The exchange to send the order to. Can remove this param?</param>
        /// <returns>True if successful</returns>
        public async Task<bool> LiquidatePosition(string symbol, string exchange)
        {
            await this.twsControllerBase.EnsureConnectedAsync();

            // Close any outstanding orders
            await this.CancelOrders(symbol);

            // Get the number of shares and direction
            var positions = await this.twsControllerBase.RequestPositions();
            var position = positions.Where(p => p.Contract.Symbol == symbol && p.Position != 0).FirstOrDefault();

            if (position == null)
            {
                return false;
            }

            // Use a REL order to exit
            string liquidationOrderDirection = string.Empty;
            if (position.Position > 0)
            {
                liquidationOrderDirection = TwsOrderActions.Sell;
            }

            if (position.Position < 0)
            {
                liquidationOrderDirection = TwsOrderActions.Buy;
            }

            Order order = new Order()
            {
                Action = liquidationOrderDirection,
                OrderType = TwsOrderType.PegToMarket,
                TotalQuantity = Math.Abs(position.Position),
            };

            position.Contract.Exchange = exchange; // TWS does not save the original traded exchange on the contract.

            int liquidationOrderId = await this.twsControllerBase.GetNextValidIdAsync();
            bool success = await this.twsControllerBase.PlaceOrderAsync(liquidationOrderId, position.Contract, order);

            return success;
        }

#pragma warning disable SA1600 // Elements should be documented
        public async Task EnsureConnectedAsync()
        {
            await this.twsControllerBase.EnsureConnectedAsync();
        }

        public async Task DisconnectAsync()
        {
            await this.twsControllerBase.DisconnectAsync();
        }

        public async Task<int> GetNextValidIdAsync()
        {
            return await this.twsControllerBase.GetNextValidIdAsync();
        }

        public async Task<int> GetNextValidIdAsync(CancellationToken cancellationToken)
        {
            return await this.twsControllerBase.GetNextValidIdAsync(cancellationToken);
        }

        public int GetNextRequestId()
        {
            return this.twsControllerBase.GetNextRequestId();
        }

        public async Task<List<OpenOrderEventArgs>> RequestOpenOrders()
        {
            return await this.twsControllerBase.RequestOpenOrders();
        }

        public async Task<List<OpenOrderEventArgs>> RequestOpenOrders(CancellationToken cancellationToken)
        {
            return await this.twsControllerBase.RequestOpenOrders(cancellationToken);
        }

        public async Task<bool> CancelOrderAsync(int orderId)
        {
            return await this.twsControllerBase.CancelOrderAsync(orderId);
        }

        public async Task<bool> CancelOrderAsync(int orderId, CancellationToken cancellationToken)
        {
            return await this.twsControllerBase.CancelOrderAsync(orderId);
        }

        public async Task<bool> PlaceOrderAsync(int orderId, Contract contract, Order order)
        {
            return await this.twsControllerBase.PlaceOrderAsync(orderId, contract, order);
        }

        public async Task<bool> PlaceOrderAsync(int orderId, Contract contract, Order order, CancellationToken cancellationToken)
        {
            return await this.twsControllerBase.PlaceOrderAsync(orderId, contract, order, cancellationToken);
        }

        public async Task<ConcurrentDictionary<string, string>> GetAccountDetailsAsync(string accountId)
        {
            return await this.twsControllerBase.GetAccountDetailsAsync(accountId);
        }

        public async Task<ConcurrentDictionary<string, string>> GetAccountDetailsAsync(string accountId, CancellationToken cancellationToken)
        {
            return await this.GetAccountDetailsAsync(accountId, cancellationToken);
        }

        public async Task<List<ContractDetails>> GetContractAsync(Contract contract)
        {
            return await this.twsControllerBase.GetContractAsync(contract);
        }

        public async Task<List<ExecutionDetailsEventArgs>> RequestExecutions()
        {
            return await this.twsControllerBase.RequestExecutions();
        }

        public async Task<List<HistoricalDataEventArgs>> GetHistoricalDataAsync(Contract contract, DateTime endDateTime, TwsDuration duration, TwsBarSizeSetting barSizeSetting, TwsHistoricalDataRequestType whatToShow, bool useRth = true, bool formatDate = true)
        {
            return await this.twsControllerBase.GetHistoricalDataAsync(contract, endDateTime, duration, barSizeSetting, whatToShow, useRth, formatDate);
        }

        public async Task<List<HistoricalDataEventArgs>> GetHistoricalDataAsync(Contract contract, DateTime endDateTime, string duration, string barSizeSetting, string whatToShow, int useRth, int formatDate)
        {
            return await this.twsControllerBase.GetHistoricalDataAsync(contract, endDateTime, duration, barSizeSetting, whatToShow, useRth, formatDate);
        }

        public void CancelHistoricalData(int requestId)
        {
            this.twsControllerBase.CancelHistoricalData(requestId);
        }

        public async Task<NewsProviderEventArgs> GetNewsProviders()
        {
            return await this.twsControllerBase.GetNewsProviders();
        }

        public async Task<List<PositionStatusEventArgs>> RequestPositions()
        {
            return await this.twsControllerBase.RequestPositions();
        }

        public async Task<List<SecurityDefinitionOptionParameterEventArgs>> RequestSecurityDefinitionOptionParameters(string underlyingSymbol, string exchange, string underlyingSecType, int underlyingConId)
        {
            return await this.twsControllerBase.RequestSecurityDefinitionOptionParameters(underlyingSymbol, exchange, underlyingSecType, underlyingConId);
        }

        public async Task<TickSnapshotEndEventArgs> RequestMarketDataAsync(
            Contract contract,
            string genericTickList,
            bool snapshot,
            bool regulatorySnapshot,
            List<TagValue> mktDataOptions)
        {
            return await this.twsControllerBase.RequestMarketDataAsync(contract, genericTickList, snapshot, regulatorySnapshot, mktDataOptions);
        }

        public async Task<MarketDataSnapshot> GetMarketDataSnapshotAsync(Contract contract)
        {
            return await this.twsControllerBase.GetMarketDataSnapshotAsync(contract);
        }

        public async Task<MarketDataSnapshot> GetMarketDataSnapshotAsync(
            Contract contract,
            string genericTickList,
            bool regulatorySnapshot,
            List<TagValue> mktDataOptions,
            CancellationToken cancellationToken)
        {
            return await this.twsControllerBase.GetMarketDataSnapshotAsync(contract, genericTickList, regulatorySnapshot, mktDataOptions, cancellationToken);
        }

        public void CancelMarketData(int requestId)
        {
            this.twsControllerBase.CancelMarketData(requestId);
        }

        public void RequestMarketDataType(int marketDataType)
        {
            this.twsControllerBase.RequestMarketDataType(marketDataType);
        }

        public async Task<RealtimeBarEventArgs> RequestRealtimeBarAsync(
            Contract contract,
            int barSize,
            string whatToShow,
            bool useRTH,
            List<TagValue> realTimeBarsOptions)
        {
            return await this.twsControllerBase.RequestRealtimeBarAsync(contract, barSize, whatToShow, useRTH, realTimeBarsOptions);
        }

        public void CancelRealtimeBars(int requestId)
        {
            this.twsControllerBase.CancelRealtimeBars(requestId);
        }

        public async Task<PnLEventArgs> RequestPnL(string accountCode, string modelCode)
        {
            return await this.twsControllerBase.RequestPnL(accountCode, modelCode);
        }

        public async Task<PnLSingleEventArgs> RequestPnLSingle(string accountCode, string modelCode, int conId)
        {
            return await this.twsControllerBase.RequestPnLSingle(accountCode, modelCode, conId);
        }

        public void CancelAccountDetails(string accountId)
        {
            this.twsControllerBase.CancelAccountDetails(accountId);
        }

        public void CancelPositions()
        {
            this.twsControllerBase.CancelPositions();
        }

        public void CancelPnL(int requestId)
        {
            this.twsControllerBase.CancelPnL(requestId);
        }

        public void CancelPnLSingle(int requestId)
        {
            this.twsControllerBase.CancelPnLSingle(requestId);
        }
#pragma warning restore SA1600 // Elements should be documented
    }
}
