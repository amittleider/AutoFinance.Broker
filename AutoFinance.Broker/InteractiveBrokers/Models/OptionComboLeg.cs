// Licensed under the Apache License, Version 2.0.

namespace AutoFinance.Broker.InteractiveBrokers.Models
{
    /// <summary>
    /// Describes a single option leg of a multi-leg (combo) order, for example one leg of a
    /// vertical spread or butterfly. The leg is resolved to an IB contract Id before the combo
    /// order is placed.
    /// </summary>
    public class OptionComboLeg
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="OptionComboLeg"/> class.
        /// </summary>
        public OptionComboLeg()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="OptionComboLeg"/> class.
        /// </summary>
        /// <param name="action">The side of the leg, "BUY" or "SELL". See <see cref="Constants.TwsOrderActions"/>.</param>
        /// <param name="ratio">The relative number of contracts for this leg, for example 2 for the body of a butterfly</param>
        /// <param name="lastTradeDateOrContractMonth">The option expiry in yyyyMMdd format</param>
        /// <param name="strike">The option strike price</param>
        /// <param name="right">The option right, "C" for a call or "P" for a put. See <see cref="Constants.TwsOptionRight"/>.</param>
        public OptionComboLeg(string action, int ratio, string lastTradeDateOrContractMonth, double strike, string right)
        {
            this.Action = action;
            this.Ratio = ratio;
            this.LastTradeDateOrContractMonth = lastTradeDateOrContractMonth;
            this.Strike = strike;
            this.Right = right;
        }

        /// <summary>
        /// Gets or sets the side of the leg, "BUY" or "SELL". See <see cref="Constants.TwsOrderActions"/>.
        /// </summary>
        public string Action { get; set; }

        /// <summary>
        /// Gets or sets the relative number of contracts for this leg.
        /// The total quantity on the order multiplies these ratios.
        /// </summary>
        public int Ratio { get; set; } = 1;

        /// <summary>
        /// Gets or sets the option expiry in yyyyMMdd format
        /// </summary>
        public string LastTradeDateOrContractMonth { get; set; }

        /// <summary>
        /// Gets or sets the option strike price
        /// </summary>
        public double Strike { get; set; }

        /// <summary>
        /// Gets or sets the option right, "C" for a call or "P" for a put. See <see cref="Constants.TwsOptionRight"/>.
        /// </summary>
        public string Right { get; set; }

        /// <summary>
        /// Gets or sets the trading class of the option, for example "SPY" for standard monthlies
        /// or "SPYW" for weeklies. Optional; set it to disambiguate when multiple option contracts
        /// match the same expiry, strike and right.
        /// </summary>
        public string TradingClass { get; set; }

        /// <summary>
        /// Gets or sets the option multiplier, for example "100". Optional; set it to disambiguate
        /// when multiple option contracts match the same expiry, strike and right.
        /// </summary>
        public string Multiplier { get; set; }
    }
}
