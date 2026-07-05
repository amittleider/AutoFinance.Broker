// Licensed under the Apache License, Version 2.0.

namespace AutoFinance.Broker.InteractiveBrokers.Models
{
    /// <summary>
    /// The option computation values (greeks) sent from the tickOptionComputation TWS endpoint.
    /// </summary>
    public class OptionGreeks
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="OptionGreeks"/> class.
        /// </summary>
        /// <param name="impliedVolatility">The implied volatility</param>
        /// <param name="delta">The option delta</param>
        /// <param name="optionPrice">The option price</param>
        /// <param name="pvDividend">The present value of dividends expected on the option's underlying</param>
        /// <param name="gamma">The option gamma</param>
        /// <param name="vega">The option vega</param>
        /// <param name="theta">The option theta</param>
        /// <param name="underlyingPrice">The price of the underlying</param>
        public OptionGreeks(
            double impliedVolatility,
            double delta,
            double optionPrice,
            double pvDividend,
            double gamma,
            double vega,
            double theta,
            double underlyingPrice)
        {
            this.ImpliedVolatility = impliedVolatility;
            this.Delta = delta;
            this.OptionPrice = optionPrice;
            this.PvDividend = pvDividend;
            this.Gamma = gamma;
            this.Vega = vega;
            this.Theta = theta;
            this.UnderlyingPrice = underlyingPrice;
        }

        /// <summary>
        /// Gets the implied volatility calculated by the TWS option modeler
        /// </summary>
        public double ImpliedVolatility
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets the option delta
        /// </summary>
        public double Delta
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets the option price
        /// </summary>
        public double OptionPrice
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets the present value of dividends expected on the option's underlying
        /// </summary>
        public double PvDividend
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets the option gamma
        /// </summary>
        public double Gamma
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets the option vega
        /// </summary>
        public double Vega
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets the option theta
        /// </summary>
        public double Theta
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets the price of the underlying
        /// </summary>
        public double UnderlyingPrice
        {
            get;
            private set;
        }
    }
}
