// Licensed under the Apache License, Version 2.0.

namespace AutoFinance.Broker.InteractiveBrokers.Constants
{
    /// <summary>
    /// This class holds the string parameter values for the option right (put or call) on TWS contracts.
    /// http://interactivebrokers.github.io/tws-api/classIBApi_1_1Contract.html
    /// </summary>
    public class TwsOptionRight
    {
        /// <summary>
        /// A call option
        /// </summary>
        public const string Call = "C";

        /// <summary>
        /// A put option
        /// </summary>
        public const string Put = "P";
    }
}
