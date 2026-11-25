using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PortfolioWatch.Models;
using PortfolioWatch.Services;

namespace PortfolioWatch;

public partial class ManageWindow : Window
{
    private readonly ObservableCollection<WatchItem> _items;
    private readonly string _csvPath;
    private readonly Action<bool, string?> _onEdited;
    private bool _fillingForm;

    public ManageWindow(ObservableCollection<WatchItem> items, string csvPath, Action<bool, string?> onEdited)
    {
        InitializeComponent();
        Topmost = true;
        _items = items;
        _csvPath = csvPath;
        _onEdited = onEdited;
        TickerList.ItemsSource = _items;
        PathText.Text = csvPath;
        _items.CollectionChanged += (_, _) => UpdateEmptyState();
        UpdateEmptyState();
        Loaded += (_, _) => SymbolBox.Focus();
    }

    protected override void OnKeyDown(System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Escape)
        {
            Close();
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        string symbol = SymbolRules.Normalize(SymbolBox.Text);
        if (symbol.Length == 0)
        {
            SetMessage("Type the ticker symbol to add.", error: true);
            SymbolBox.Focus();
            return;
        }

        if (!SymbolRules.IsValid(symbol))
        {
            SetMessage("Use a Yahoo symbol such as AAPL, BRK-B, or BTC-USD.", error: true);
            SymbolBox.Focus();
            return;
        }

        bool alert = AlertCheck.IsChecked == true;
        decimal? target = null;
        if (alert)
        {
            if (!TryParsePrice(PriceBox.Text, out decimal price))
            {
                SetMessage("Type the target price for the alert.", error: true);
                PriceBox.Focus();
                return;
            }

            target = price;
        }

        WatchItem? existing = _items.FirstOrDefault(item => item.Symbol.Equals(symbol, StringComparison.OrdinalIgnoreCase));
        if (existing is null)
        {
            if (_items.Count >= SymbolRules.MaxTickers)
            {
                SetMessage($"The ticker holds up to {SymbolRules.MaxTickers} symbols.", error: true);
                return;
            }

            var created = new WatchItem(symbol);
            created.SetAlert(alert, target, latched: false);
            _items.Add(created);
            TickerList.SelectedItem = created;
            TickerList.ScrollIntoView(created);
            SetMessage(alert
                ? $"{symbol} added. Alert armed at {WatchItem.FormatPrice(target!.Value, null)}."
                : $"{symbol} added.", error: false);
            _onEdited(true, symbol);
            return;
        }

        bool hadAlert = existing.AlertEnabled;
        existing.SetAlert(alert, target, latched: false);
        TickerList.SelectedItem = existing;
        TickerList.ScrollIntoView(existing);
        SetMessage(alert
            ? $"{symbol} updated. Alert armed at {WatchItem.FormatPrice(target!.Value, existing.Currency)}."
            : hadAlert ? $"{symbol} updated. Alert removed." : $"{symbol} updated.", error: false);
        _onEdited(false, symbol);
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        string symbol = SymbolRules.Normalize(SymbolBox.Text);
        if (symbol.Length == 0)
        {
            SetMessage("Type the ticker symbol to delete.", error: true);
            SymbolBox.Focus();
            return;
        }

        WatchItem? existing = _items.FirstOrDefault(item => item.Symbol.Equals(symbol, StringComparison.OrdinalIgnoreCase));
        if (existing is null)
        {
            SetMessage($"{symbol} is not on the ticker.", error: true);
            return;
        }

        _items.Remove(existing);
        SymbolBox.Clear();
        AlertCheck.IsChecked = false;
        PriceBox.Clear();
        SetMessage($"{symbol} removed.", error: false);
        _onEdited(true, null);
    }

    private void TickerList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_fillingForm || TickerList.SelectedItem is not WatchItem item)
            return;

        _fillingForm = true;
        SymbolBox.Text = item.Symbol;
        AlertCheck.IsChecked = item.AlertEnabled;
        PriceBox.Text = item.AlertPrice?.ToString(CultureInfo.CurrentCulture) ?? "";
        _fillingForm = false;
    }

    private void ShowFile_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_csvPath)!);
            if (!File.Exists(_csvPath))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = Path.GetDirectoryName(_csvPath)!,
                    UseShellExecute = true
                });
                return;
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"/select,\"{_csvPath}\"",
                UseShellExecute = true
            });
        }
        catch (Exception)
        {
            SetMessage("Couldn't open the watchlist file.", error: true);
        }
    }

    private void UpdateEmptyState()
        => EmptyListText.Visibility = _items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

    private void SetMessage(string text, bool error)
    {
        MessageText.Text = text;
        MessageText.Foreground = error
            ? new SolidColorBrush(Color.FromRgb(0xA1, 0x26, 0x22))
            : new SolidColorBrush(Color.FromRgb(0x14, 0x7A, 0x43));
    }

    private static bool TryParsePrice(string text, out decimal price)
    {
        string cleaned = text.Trim().TrimStart('$').Replace(",", "");
        if (decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.CurrentCulture, out price) && price > 0)
            return true;
        return decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out price) && price > 0;
    }
}
