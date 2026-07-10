# OpenTWS for .NET

An async wrapper around the Interactive Brokers TWS API. The official API is callback-based and multithreaded; this library makes it look single-threaded to the user, so every request is a plain `async` method call that returns its result. It targets .NET 8 and runs on Linux, Windows, and macOS.

It is built on top of Interactive Brokers' own C# client, which is repackaged for modern .NET in [ib-api-dotnet](https://github.com/OpenTWS/ib-api-dotnet).

## Install

```sh
dotnet add package OpenTws
```

This library was previously published as [AutoFinance.Broker](https://www.nuget.org/packages/AutoFinance.Broker/), named after a project that no longer exists. The old package is deprecated in favor of `OpenTws`.

## Warning - Important

Running integration tests will place real orders in TWS. Only run integration tests against a paper trading account.

## How to use

Use the `TwsController` object to call into TWS methods.

```C#
TwsObjectFactory twsObjectFactory = new TwsObjectFactory("localhost", 7497, 1); // 7497 = TWS paper trading
TwsController twsController = twsObjectFactory.TwsController;

await twsController.EnsureConnectedAsync();
```

Place an order

```C#
Contract contract = new Contract
{
    SecType = TwsContractSecType.Stock,
    Symbol = "MSFT",
    Exchange = TwsExchange.Smart,
    PrimaryExch = TwsExchange.Island,
};

Order order = new Order
{
    Action = "BUY",
    OrderType = "MKT",
    TotalQuantity = 1
};

int orderId = await twsController.GetNextValidIdAsync();
bool successfullyPlaced = await twsController.PlaceOrderAsync(orderId, contract, order);
```

Get a list of the current positions

```C#
List<PositionStatusEventArgs> positionStatusEvents = await twsController.RequestPositions();
```

Get various account information

```C#
string accountId = "DU1052488";
ConcurrentDictionary<string, string> accountUpdates = await twsController.GetAccountDetailsAsync(accountId);
```

Get historical data

```C#
Contract contract = new Contract
{
    SecType = TwsContractSecType.Stock,
    Symbol = "MSFT",
    Exchange = TwsExchange.Smart,
    PrimaryExch = TwsExchange.Island,
};

List<HistoricalDataEventArgs> historicalDataEvents = await twsController.GetHistoricalDataAsync(
    contract,
    DateTime.Now,
    TwsDuration.OneMonth,
    TwsBarSizeSetting.OneDay,
    TwsHistoricalDataRequestType.Midpoint);
```

Cancel an order

```C#
bool cancelationAcknowledged = await twsController.CancelOrderAsync(orderId);
```

Place a bracket order (Entry + Stop loss + Take profit), where the entry order is pegged to the market.

```C#
bool orderAck = await twsController.PlaceBracketOrder(contract, entryAction, quantity, takePrice, stopPrice);
```

### Multi-leg (combo) options orders — spreads, butterflies, etc.

Multi-leg option strategies should be placed as a single native TWS combo ("BAG") order, not as separate orders per leg. TWS then links the legs into one trade: they fill together at the net price, appear as one order in TWS, and there's no leg-in risk. Use `PlaceOptionComboOrderAsync`, which resolves each leg to its IB contract Id and places one combo order.

Pricing conventions for combo limit orders:

* `LmtPrice` is the **net price of the whole combo, per spread**. A positive price pays a debit, a **negative price receives a credit**.
* `TotalQuantity` is the number of spreads. The leg ratios are multiplied by it, e.g. `TotalQuantity = 2` with ratios 1/1 trades 2 contracts per leg.
* Define the legs exactly as they should execute and use `Action = "BUY"` on the order. Selling the combo instead reverses every leg.

Bear call spread (credit vertical): sell the 30 call, buy the 35 call, 2 spreads, for a net credit of at least $1.10 per spread.

```C#
var legs = new List<OptionComboLeg>
{
    new OptionComboLeg(TwsOrderActions.Sell, 1, "20260821", 30, TwsOptionRight.Call),
    new OptionComboLeg(TwsOrderActions.Buy, 1, "20260821", 35, TwsOptionRight.Call),
};

Order order = new Order
{
    Action = TwsOrderActions.Buy,
    OrderType = TwsOrderType.Limit,
    TotalQuantity = 2,
    LmtPrice = -1.10, // Negative limit price = receive a credit
    Tif = TwsTimeInForce.Day,
};

bool orderAck = await twsController.PlaceOptionComboOrderAsync("INVH", legs, order);
```

Bull call spread (debit vertical): buy the 50 call, sell the 55 call, paying up to $1.55 per spread.

```C#
var legs = new List<OptionComboLeg>
{
    new OptionComboLeg(TwsOrderActions.Buy, 1, "20260821", 50, TwsOptionRight.Call),
    new OptionComboLeg(TwsOrderActions.Sell, 1, "20260821", 55, TwsOptionRight.Call),
};

Order order = new Order
{
    Action = TwsOrderActions.Buy,
    OrderType = TwsOrderType.Limit,
    TotalQuantity = 2,
    LmtPrice = 1.55, // Positive limit price = pay a debit
    Tif = TwsTimeInForce.Day,
};

bool orderAck = await twsController.PlaceOptionComboOrderAsync("FSBC", legs, order);
```

Put broken wing butterfly: buy the 710 put, sell 2x the 725 put, buy the 730 put. Ratios express the 1/2/1 structure, so `TotalQuantity = 3` trades 3/6/3 contracts.

```C#
var legs = new List<OptionComboLeg>
{
    new OptionComboLeg(TwsOrderActions.Buy, 1, "20260918", 710, TwsOptionRight.Put),
    new OptionComboLeg(TwsOrderActions.Sell, 2, "20260918", 725, TwsOptionRight.Put),
    new OptionComboLeg(TwsOrderActions.Buy, 1, "20260918", 730, TwsOptionRight.Put),
};

Order order = new Order
{
    Action = TwsOrderActions.Buy,
    OrderType = TwsOrderType.Limit,
    TotalQuantity = 3,
    LmtPrice = -0.49, // Collect a credit of at least 0.49 per butterfly
    Tif = TwsTimeInForce.Day,
};

bool orderAck = await twsController.PlaceOptionComboOrderAsync("SPY", legs, order);
```

If several option contracts match a leg (for example SPY standard vs. weekly expirations), disambiguate with the optional `TradingClass` property on the leg (`"SPY"` for monthlies, `"SPYW"` for weeklies).

To inspect or customize the combo contract before placing the order, build it separately:

```C#
Contract comboContract = await twsController.CreateOptionComboContractAsync("SPY", legs);
int orderId = await twsController.GetNextValidIdAsync();
bool orderAck = await twsController.PlaceOrderAsync(orderId, comboContract, order);
```

Check out the tests in [TwsControllerBaseTests.cs](AutoFinance.Broker.IntegrationTests/InteractiveBrokers/Controllers/TwsControllerBaseTests.cs) and [TwsControllerTests.cs](AutoFinance.Broker.IntegrationTests/InteractiveBrokers/Controllers/TwsControllerTests.cs) for more examples. A full list of implemented APIs can be found in [the TwsController](AutoFinance.Broker/InteractiveBrokers/Controllers/TwsController.cs).

## How it works

The official IB client is callback-based: you send a request on one channel and the results arrive later on other channels, on a different thread. Each method in [TwsControllerBase](AutoFinance.Broker/InteractiveBrokers/Controllers/TwsControllerBase.cs) bridges the two styles: it subscribes to the callbacks belonging to its request, sends the request, and completes a `Task` when the matching end-of-response callback arrives.

A few design notes so you know what you're getting:

* Request/response only. Methods return plain results; there is no background state synchronization and no live-updating order or ticker objects. If you need the current positions twice, request them twice.
* Most methods have an overload accepting a `CancellationToken` for timeouts.
* Market data is snapshot-based (`GetMarketDataSnapshotAsync`), including option greeks.

If you want the same idea in Python, [ib_async](https://github.com/ib-api-reloaded/ib_async) is the established library there.

## The OpenTWS project

| Repository | Description | Distribution |
|---|---|---|
| [opentws-dotnet](https://github.com/OpenTWS/opentws-dotnet) | Async .NET client library for the TWS API (this repository) | [`OpenTws`](https://www.nuget.org/packages/OpenTws/) on NuGet |
| [opentws-mcp](https://github.com/OpenTWS/opentws-mcp) | Read-only MCP server exposing TWS data to AI clients like Claude | [`ghcr.io/opentws/opentws-mcp`](https://github.com/OpenTWS/opentws-mcp/pkgs/container/opentws-mcp) |
| [ib-api-dotnet](https://github.com/OpenTWS/ib-api-dotnet) | Interactive Brokers' official C# client, repackaged for modern .NET | [`OpenTws.IbApi`](https://www.nuget.org/packages/OpenTws.IbApi/) on NuGet |

## Build

[![Build Status](https://dev.azure.com/amittleider/AutoFinance.Broker/_apis/build/status/amittleider.AutoFinance.Broker?branchName=master)](https://dev.azure.com/amittleider/AutoFinance.Broker/_build/latest?definitionId=5&branchName=master)

## Disclaimer

OpenTWS is an unofficial, community-maintained project and is not affiliated with or endorsed by Interactive Brokers.
