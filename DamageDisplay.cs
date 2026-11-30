using System;
using System.Globalization;

namespace Sendev.SephiriaDps
{
    internal static class DamageDisplay
    {
        internal const int MaxPairLength=15;
        private static readonly string[] Suffix={"","K","M","B"};
        internal static string Pair(double dps,double total) => Compact(dps)+" / "+Compact(total);
        internal static string Compact(double value)
        {
            if(double.IsNaN(value) || double.IsInfinity(value) || value<=0) return "0";
            if(value<999.5) return Math.Round(value,MidpointRounding.AwayFromZero).ToString("0",CultureInfo.InvariantCulture);
            int unit=1;
            double amount=value/1000;
            while(unit<3 && Math.Round(amount,1,MidpointRounding.AwayFromZero)>=1000)
            {
                amount/=1000;
                unit++;
            }
            var rounded=Math.Round(amount,1,MidpointRounding.AwayFromZero);
            if(rounded<1000) return rounded.ToString("0.#",CultureInfo.InvariantCulture)+Suffix[unit];
            return value.ToString("0e0",CultureInfo.InvariantCulture);
        }
    }
}