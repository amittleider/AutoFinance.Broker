// Licensed under the Apache License, Version 2.0.

namespace AutoFinance.Broker.InteractiveBrokers.Models
{
    /// <summary>
    /// An accumulated snapshot of market data for a single contract.
    /// Built by collecting tickPrice, tickSize and tickOptionComputation callbacks
    /// until tickSnapshotEnd is received from TWS.
    /// Delayed tick types (market data type 3/4) are mapped onto the same properties
    /// as their live counterparts, so consumers don't need to care about the feed level.
    /// </summary>
    public class MarketDataSnapshot
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="MarketDataSnapshot"/> class.
        /// </summary>
        /// <param name="tickerId">The ticker (request) id of the snapshot request</param>
        public MarketDataSnapshot(int tickerId)
        {
            this.TickerId = tickerId;
        }

        /// <summary>
        /// Gets the ticker (request) id of the snapshot request
        /// </summary>
        public int TickerId
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets a value indicating whether the snapshot completed normally (tickSnapshotEnd was received).
        /// False means the snapshot timed out or was cancelled and may contain partial data.
        /// </summary>
        public bool IsComplete
        {
            get;
            internal set;
        }

        /// <summary>
        /// Gets the bid price
        /// </summary>
        public double? BidPrice
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets the ask price
        /// </summary>
        public double? AskPrice
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets the last traded price
        /// </summary>
        public double? LastPrice
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets the open price of the day
        /// </summary>
        public double? OpenPrice
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets the high price of the day
        /// </summary>
        public double? HighPrice
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets the low price of the day
        /// </summary>
        public double? LowPrice
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets the previous close price
        /// </summary>
        public double? ClosePrice
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets the bid size
        /// </summary>
        public int? BidSize
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets the ask size
        /// </summary>
        public int? AskSize
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets the last trade size
        /// </summary>
        public int? LastSize
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets the daily volume
        /// </summary>
        public int? Volume
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets the option greeks computed from the bid price (options only)
        /// </summary>
        public OptionGreeks BidGreeks
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets the option greeks computed from the ask price (options only)
        /// </summary>
        public OptionGreeks AskGreeks
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets the option greeks computed from the last price (options only)
        /// </summary>
        public OptionGreeks LastGreeks
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets the option greeks computed by the TWS option model (options only)
        /// </summary>
        public OptionGreeks ModelGreeks
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets a value indicating whether any tick data has been applied to this snapshot
        /// </summary>
        public bool HasData
        {
            get
            {
                return this.BidPrice.HasValue
                    || this.AskPrice.HasValue
                    || this.LastPrice.HasValue
                    || this.ClosePrice.HasValue
                    || this.OpenPrice.HasValue
                    || this.HighPrice.HasValue
                    || this.LowPrice.HasValue
                    || this.BidSize.HasValue
                    || this.AskSize.HasValue
                    || this.LastSize.HasValue
                    || this.Volume.HasValue
                    || this.BidGreeks != null
                    || this.AskGreeks != null
                    || this.LastGreeks != null
                    || this.ModelGreeks != null;
            }
        }

        /// <summary>
        /// Applies a tickPrice callback value to the snapshot.
        /// Live and delayed tick types map onto the same properties.
        /// Negative prices (TWS sends -1 when a value is unavailable) are ignored.
        /// </summary>
        /// <param name="field">The tick type field id</param>
        /// <param name="price">The price</param>
        public void ApplyTickPrice(int field, double price)
        {
            if (price < 0)
            {
                return;
            }

            switch (field)
            {
                case 1: // BID
                case 66: // DELAYED_BID
                    this.BidPrice = price;
                    break;
                case 2: // ASK
                case 67: // DELAYED_ASK
                    this.AskPrice = price;
                    break;
                case 4: // LAST
                case 68: // DELAYED_LAST
                    this.LastPrice = price;
                    break;
                case 6: // HIGH
                case 72: // DELAYED_HIGH
                    this.HighPrice = price;
                    break;
                case 7: // LOW
                case 73: // DELAYED_LOW
                    this.LowPrice = price;
                    break;
                case 9: // CLOSE
                case 75: // DELAYED_CLOSE
                    this.ClosePrice = price;
                    break;
                case 14: // OPEN
                case 76: // DELAYED_OPEN
                    this.OpenPrice = price;
                    break;
                default:
                    break;
            }
        }

        /// <summary>
        /// Applies a tickSize callback value to the snapshot.
        /// Live and delayed tick types map onto the same properties.
        /// </summary>
        /// <param name="field">The tick type field id</param>
        /// <param name="size">The size</param>
        public void ApplyTickSize(int field, int size)
        {
            if (size < 0)
            {
                return;
            }

            switch (field)
            {
                case 0: // BID_SIZE
                case 69: // DELAYED_BID_SIZE
                    this.BidSize = size;
                    break;
                case 3: // ASK_SIZE
                case 70: // DELAYED_ASK_SIZE
                    this.AskSize = size;
                    break;
                case 5: // LAST_SIZE
                case 71: // DELAYED_LAST_SIZE
                    this.LastSize = size;
                    break;
                case 8: // VOLUME
                case 74: // DELAYED_VOLUME
                    this.Volume = size;
                    break;
                default:
                    break;
            }
        }

        /// <summary>
        /// Applies a tickOptionComputation callback value to the snapshot.
        /// Live and delayed tick types map onto the same properties.
        /// </summary>
        /// <param name="field">The tick type field id</param>
        /// <param name="greeks">The option computation values</param>
        public void ApplyOptionComputation(int field, OptionGreeks greeks)
        {
            switch (field)
            {
                case 10: // BID_OPTION_COMPUTATION
                case 80: // DELAYED_BID_OPTION
                    this.BidGreeks = greeks;
                    break;
                case 11: // ASK_OPTION_COMPUTATION
                case 81: // DELAYED_ASK_OPTION
                    this.AskGreeks = greeks;
                    break;
                case 12: // LAST_OPTION_COMPUTATION
                case 82: // DELAYED_LAST_OPTION
                    this.LastGreeks = greeks;
                    break;
                case 13: // MODEL_OPTION
                case 83: // DELAYED_MODEL_OPTION
                    this.ModelGreeks = greeks;
                    break;
                default:
                    break;
            }
        }
    }
}
