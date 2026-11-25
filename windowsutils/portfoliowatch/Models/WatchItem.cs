using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace PortfolioWatch.Models;

public sealed class WatchItem : INotifyPropertyChanged
{
    private decimal? _lastPrice;
    private string? _currency;
    private string _priceText = "—";
    private string _changeText = "Loading…";
    private string _changeShort = "";
    private string _nameText = "";
    private string _alertSummary = "No alert";
    private bool _hasQuote;
    private bool _isDown;

    public WatchItem(string symbol)
    {
        Symbol = symbol;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Symbol { get; }

    public bool AlertEnabled { get; private set; }

    public decimal? AlertPrice { get; private set; }

    public bool AlertLatched { get; private set; }

    public decimal? LastPrice => _lastPrice;

    public string? Currency => _currency;

    public string PriceText => _priceText;

    public string ChangeText => _changeText;

    public string ChangeShort => _changeShort;

    public string NameText => _nameText;

    public string AlertSummary => _alertSummary;

    public bool HasQuote => _hasQuote;

    public bool IsDown => _isDown;

    public bool ShowName => _nameText.Length > 0;

    public bool ShowAlert => AlertEnabled && AlertPrice is not null;

    public SavedTicker ToSaved()
        => new(Symbol, AlertEnabled && AlertPrice is not null, AlertEnabled ? AlertPrice : null, AlertEnabled && AlertLatched);

    public void SetAlert(bool enabled, decimal? price, bool latched)
    {
        AlertEnabled = enabled && price is > 0;
        AlertPrice = AlertEnabled ? price : null;
        AlertLatched = AlertEnabled && latched;
        RefreshAlertText();
        OnPropertyChanged(nameof(AlertEnabled));
        OnPropertyChanged(nameof(AlertPrice));
        OnPropertyChanged(nameof(AlertLatched));
        OnPropertyChanged(nameof(ShowAlert));
    }

    public void LatchAlert()
    {
        if (!AlertEnabled || AlertLatched)
            return;

        AlertLatched = true;
        RefreshAlertText();
        OnPropertyChanged(nameof(AlertLatched));
    }

    public void ClearLatch()
    {
        if (!AlertLatched)
            return;

        AlertLatched = false;
        RefreshAlertText();
        OnPropertyChanged(nameof(AlertLatched));
    }

    public void ApplyQuote(decimal price, double changePercent, string? name, string? currency)
    {
        double rounded = Math.Round(changePercent, 2, MidpointRounding.AwayFromZero);
        bool down = rounded < 0;
        string? nextCurrency = string.IsNullOrWhiteSpace(currency) ? _currency : currency;
        string priceText = FormatPrice(price, nextCurrency);
        string changeText = FormatChange(rounded, includeToday: true);
        string changeShort = FormatChange(rounded, includeToday: false);
        string nameText = string.IsNullOrWhiteSpace(name) ? _nameText : name.Trim();

        bool changed = _lastPrice != price
            || _changeText != changeText
            || _isDown != down
            || !_hasQuote
            || _currency != nextCurrency
            || _nameText != nameText;

        _lastPrice = price;
        _currency = nextCurrency;
        _hasQuote = true;
        _isDown = down;
        _priceText = priceText;
        _changeText = changeText;
        _changeShort = changeShort;
        _nameText = nameText;

        if (!changed)
            return;

        OnPropertyChanged(nameof(PriceText));
        OnPropertyChanged(nameof(ChangeText));
        OnPropertyChanged(nameof(ChangeShort));
        OnPropertyChanged(nameof(NameText));
        OnPropertyChanged(nameof(ShowName));
        OnPropertyChanged(nameof(HasQuote));
        OnPropertyChanged(nameof(IsDown));
        RefreshAlertText();
    }

    public void MarkUnavailable()
    {
        if (_hasQuote || _changeText == "No quote")
            return;

        _changeText = "No quote";
        _changeShort = "No quote";
        OnPropertyChanged(nameof(ChangeText));
        OnPropertyChanged(nameof(ChangeShort));
    }

    public static string FormatPrice(decimal price, string? currency)
    {
        int decimals = Math.Abs(price) >= 1m ? 2 : 4;
        string text = price.ToString("N" + decimals, CultureInfo.CurrentCulture);
        if (string.IsNullOrWhiteSpace(currency) || currency.Equals("USD", StringComparison.OrdinalIgnoreCase))
            return "$" + text;

        return text + " " + currency;
    }

    public static string FormatChange(double roundedPercent, bool includeToday)
    {
        string number = Math.Abs(roundedPercent).ToString("0.00", CultureInfo.CurrentCulture);
        string core = roundedPercent < 0
            ? "-" + number + "%"
            : roundedPercent > 0
                ? "+" + number + "%"
                : "0.00%";
        return includeToday ? core + " today" : core;
    }

    private void RefreshAlertText()
    {
        if (!AlertEnabled || AlertPrice is not decimal price)
            _alertSummary = "No alert";
        else
        {
            string text = "Alert at " + FormatPrice(price, _currency);
            _alertSummary = AlertLatched ? text + " · sent" : text;
        }

        OnPropertyChanged(nameof(AlertSummary));
        OnPropertyChanged(nameof(ShowAlert));
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
