namespace PortfolioWatch.Models;

public sealed record SavedTicker(string Symbol, bool AlertEnabled, decimal? AlertPrice, bool AlertLatched);
