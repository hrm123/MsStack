namespace PortfolioWatch.Services;

/// <summary>
/// Decides when a last price has reached a target.
/// Equality uses the quote precision (cents for prices of 1 or more) so a print
/// that lands on the target counts, and a jump from one side to the other counts
/// even if no poll landed exactly on the price.
/// </summary>
public static class AlertRules
{
    public static bool IsReached(decimal? previous, decimal current, decimal target)
    {
        if (PriceEquals(current, target))
            return true;

        if (previous is not decimal prior || PriceEquals(prior, target))
            return false;

        return (prior < target && current > target)
            || (prior > target && current < target);
    }

    public static bool PriceEquals(decimal price, decimal target)
    {
        int decimals = DecimalPlaces(target);
        return Math.Round(price, decimals, MidpointRounding.AwayFromZero)
            == Math.Round(target, decimals, MidpointRounding.AwayFromZero);
    }

    private static int DecimalPlaces(decimal target)
    {
        decimal abs = Math.Abs(target);
        if (abs >= 1m)
            return 2;
        if (abs >= 0.01m)
            return 4;
        return 6;
    }
}
