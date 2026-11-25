using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using PortfolioWatch.Models;
using PortfolioWatch.Services;

namespace PortfolioWatch;

public partial class MainWindow : Window
{
    private const double BarHeight = 300;
    private const double StripWidth = 372;
    private const double ScrollPixelsPerSecond = 52;

    public static readonly DependencyProperty HorizontalScrollingProperty =
        DependencyProperty.Register(
            nameof(HorizontalScrolling),
            typeof(bool),
            typeof(MainWindow),
            new PropertyMetadata(false, OnHorizontalScrollingChanged));

    public bool HorizontalScrolling
    {
        get => (bool)GetValue(HorizontalScrollingProperty);
        set => SetValue(HorizontalScrollingProperty, value);
    }

    private readonly PortfolioStore _store = new();
    private readonly QuoteService _quotes = new();
    private readonly ObservableCollection<WatchItem> _items = [];
    private readonly ObservableCollection<WatchItem> _strip = [];
    private readonly List<AlertWindow> _alerts = [];
    private readonly DispatcherTimer _poll = new() { Interval = TimeSpan.FromSeconds(30) };

    private ItemsControl? _stripControl;
    private TranslateTransform? _shift;
    private CancellationTokenSource? _refreshCts;
    private ManageWindow? _manage;
    private int _layoutGeneration;
    private int _rebuildAttempts;
    private int _copyCount;
    private double _copyExtent;
    private double _offset;
    private bool _sourceReady;
    private long _lastStamp;
    private bool _manualPaused;
    private bool _hoverPaused;
    private bool _hasUpdate;
    private bool _renderingHooked;

    public MainWindow()
    {
        InitializeComponent();

        IReadOnlyList<SavedTicker> savedTickers = _store.Load(out string? loadError);
        foreach (SavedTicker saved in savedTickers)
        {
            var item = new WatchItem(saved.Symbol);
            item.SetAlert(saved.AlertEnabled, saved.AlertPrice, saved.AlertLatched);
            _items.Add(item);
        }

        if (loadError is not null)
            SetStatus(loadError);

        _stripControl = StripItems;
        StripItems.ItemsSource = _strip;
        _shift = new TranslateTransform();
        StripItems.RenderTransform = _shift;

        _poll.Tick += (_, _) => _ = RefreshAsync();
        SizeChanged += (_, args) =>
        {
            double delta = HorizontalScrolling
                ? Math.Abs(args.NewSize.Width - args.PreviousSize.Width)
                : Math.Abs(args.NewSize.Height - args.PreviousSize.Height);
            if (delta < 1 && _copyExtent > 1)
                return;
            RebuildStrip();
        };
        Viewport.MouseEnter += (_, _) =>
        {
            _hoverPaused = true;
            _lastStamp = 0;
        };
        Viewport.MouseLeave += (_, _) => _hoverPaused = false;
        Viewport.PreviewMouseWheel += OnMouseWheel;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _sourceReady = true;
        PlaceWindow();
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
    }

    protected override void OnClosed(EventArgs e)
    {
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        if (_renderingHooked)
            CompositionTarget.Rendering -= OnRendering;
        _poll.Stop();
        try
        {
            _refreshCts?.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }

        _refreshCts?.Dispose();
        foreach (AlertWindow alert in _alerts.ToList())
            alert.Close();
        _manage?.Close();
        _quotes.Dispose();
        base.OnClosed(e);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        HookRendering();
        RebuildStrip();
        _poll.Start();
        _ = RefreshAsync();
    }

    private void HookRendering()
    {
        if (_renderingHooked)
            return;
        CompositionTarget.Rendering += OnRendering;
        _renderingHooked = true;
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        Dispatcher.BeginInvoke(() =>
        {
            PlaceWindow();
            RebuildStrip();
            PositionAlerts();
        });
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        if (_shift is null || _copyExtent <= 1 || _manualPaused || _hoverPaused || _items.Count == 0)
        {
            _lastStamp = 0;
            return;
        }

        long now = Stopwatch.GetTimestamp();
        if (_lastStamp == 0)
        {
            _lastStamp = now;
            return;
        }

        double seconds = (now - _lastStamp) / (double)Stopwatch.Frequency;
        _lastStamp = now;
        if (seconds <= 0 || seconds > 0.1)
            seconds = 0.016;

        _offset -= ScrollPixelsPerSecond * seconds;
        NormalizeOffset();
        ApplyOffset();
    }

    private void OnMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (_copyExtent <= 1 || _shift is null)
            return;

        _offset -= e.Delta * 0.45;
        NormalizeOffset();
        ApplyOffset();
        _lastStamp = 0;
        e.Handled = true;
    }

    private void ApplyOffset()
    {
        if (_shift is null)
            return;

        if (HorizontalScrolling)
        {
            _shift.X = _offset;
            _shift.Y = 0;
        }
        else
        {
            _shift.X = 0;
            _shift.Y = _offset;
        }
    }

    private void NormalizeOffset()
    {
        if (_copyExtent <= 1)
        {
            _offset = 0;
            return;
        }

        while (_offset <= -_copyExtent)
            _offset += _copyExtent;
        while (_offset > 0)
            _offset -= _copyExtent;
    }

    private void RebuildStrip()
    {
        int generation = ++_layoutGeneration;
        _rebuildAttempts = 0;
        _strip.Clear();
        _copyCount = 0;
        _copyExtent = 0;
        _offset = 0;
        if (_shift is not null)
        {
            _shift.X = 0;
            _shift.Y = 0;
        }

        EmptyState.Visibility = _items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (_items.Count == 0 || _stripControl is null)
            return;

        foreach (WatchItem item in _items)
            _strip.Add(item);
        _copyCount = 1;
        Dispatcher.BeginInvoke(() => FinishRebuild(generation), DispatcherPriority.Loaded);
    }

    private void FinishRebuild(int generation)
    {
        if (generation != _layoutGeneration || _stripControl is null || _items.Count == 0)
            return;

        bool horizontal = HorizontalScrolling;
        if (horizontal)
        {
            _stripControl.Width = double.NaN;
            _stripControl.Height = Math.Max(1, Viewport.ActualHeight);
        }
        else
        {
            _stripControl.Height = double.NaN;
            _stripControl.Width = Math.Max(1, Viewport.ActualWidth);
        }

        _stripControl.UpdateLayout();
        double measured = horizontal ? _stripControl.ActualWidth : _stripControl.ActualHeight;
        double oneCopy = _copyCount == 0 ? 0 : measured / _copyCount;
        double viewport = horizontal ? Viewport.ActualWidth : Viewport.ActualHeight;
        if (oneCopy < 1 || viewport < 10)
        {
            if (++_rebuildAttempts < 8)
                Dispatcher.BeginInvoke(() => FinishRebuild(generation), DispatcherPriority.Background);
            return;
        }

        int copies = Math.Max(2, (int)Math.Ceiling(viewport / oneCopy) + 1);
        if (copies != _copyCount)
        {
            _strip.Clear();
            for (int copy = 0; copy < copies; copy++)
            {
                foreach (WatchItem item in _items)
                    _strip.Add(item);
            }

            _copyCount = copies;
        }

        _copyExtent = oneCopy;
        _offset = 0;
        ApplyOffset();
    }

    private async Task RefreshAsync()
    {
        try
        {
            _refreshCts?.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }

        var cts = new CancellationTokenSource();
        _refreshCts = cts;
        List<string> symbols = _items.Select(item => item.Symbol).ToList();
            if (symbols.Count == 0)
        {
            if (!_hasUpdate)
                SetStatus("Add a ticker to start watching");
            return;
        }

        if (!_hasUpdate)
            SetStatus("Updating prices…");

        try
        {
            IReadOnlyDictionary<string, QuoteResult> results =
                await _quotes.GetQuotesAsync(symbols, cts.Token).ConfigureAwait(true);
            if (cts.IsCancellationRequested || !ReferenceEquals(_refreshCts, cts))
                return;

            ApplyResults(results);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
            if (!cts.IsCancellationRequested)
                SetStatus("Couldn't reach Yahoo Finance");
        }
    }

    private void ApplyResults(IReadOnlyDictionary<string, QuoteResult> results)
    {
        int success = 0;
        int missing = 0;
        bool rateLimited = false;

        foreach (WatchItem item in _items.ToList())
        {
            if (!results.TryGetValue(item.Symbol, out QuoteResult result))
            {
                item.MarkUnavailable();
                missing++;
                continue;
            }

            if (result.Quote is QuoteSnapshot quote)
            {
                decimal? previous = item.LastPrice;
                item.ApplyQuote(quote.Price, quote.ChangePercent, quote.ShortName, quote.Currency);
                ConsiderAlert(item, previous, quote.Price);
                success++;
                continue;
            }

            item.MarkUnavailable();
            if (result.Error == QuoteError.RateLimited)
                rateLimited = true;
            else
                missing++;
        }

        _hasUpdate = success > 0;
        if (success == 0 && rateLimited)
            SetStatus("Yahoo Finance is rate-limiting requests. Retrying shortly.");
        else if (success == 0)
            SetStatus("Couldn't reach Yahoo Finance");
        else if (missing > 0)
            SetStatus($"Updated {DateTime.Now:t} · {missing} without a quote");
        else
            SetStatus($"Updated {DateTime.Now:t} · {_items.Count} tickers");
    }

    private void ConsiderAlert(WatchItem item, decimal? previous, decimal current)
    {
        if (!item.AlertEnabled || item.AlertPrice is not decimal target)
            return;

        if (item.AlertLatched)
        {
            if (!AlertRules.PriceEquals(current, target))
            {
                item.ClearLatch();
                SavePortfolio();
            }

            return;
        }

        if (!AlertRules.IsReached(previous, current, target))
            return;

        item.LatchAlert();
        SavePortfolio();
        ShowAlertPopup(item, current, target);
    }

    private void ShowAlertPopup(WatchItem item, decimal lastPrice, decimal target)
    {
        if (_alerts.Any(alert => alert.Symbol == item.Symbol))
            return;

        try
        {
            SystemSounds.Exclamation.Play();
        }
        catch (Exception)
        {
            // Sound is optional if the device has no output.
        }

        string targetText = WatchItem.FormatPrice(target, item.Currency);
        string lastText = WatchItem.FormatPrice(lastPrice, item.Currency);
        var window = new AlertWindow(item.Symbol, targetText, lastText);
        window.Closed += (_, _) =>
        {
            _alerts.Remove(window);
            PositionAlerts();
        };
        window.Loaded += (_, _) => PositionAlerts();
        _alerts.Add(window);
        window.Show();
        PositionAlerts();
    }

    private void PositionAlerts()
    {
        double top;
        double left;
        if (HorizontalScrolling)
        {
            top = Top + Height + 12;
            left = Left + Width - 416;
            if (left < Left + 8)
                left = Left + 8;
        }
        else
        {
            left = Left - 416;
            if (left < 8)
                left = 8;
            top = Top + 16;
        }

        foreach (AlertWindow alert in _alerts)
        {
            alert.Left = left;
            alert.Top = top;
            top += alert.ActualHeight > 1 ? alert.ActualHeight + 10 : 180;
        }
    }

    private void OnPortfolioEdited(bool membershipChanged, string? symbol)
    {
        SavePortfolio();
        if (_items.Count == 0)
        {
            SetStatus("Add a ticker to start watching");
            _hasUpdate = false;
        }

        if (membershipChanged)
            RebuildStrip();

        if (symbol is not null)
        {
            WatchItem? item = _items.FirstOrDefault(candidate => candidate.Symbol == symbol);
            if (item?.LastPrice is decimal price)
                ConsiderAlert(item, price, price);
        }

        _ = RefreshAsync();
    }

    private void SavePortfolio()
    {
        try
        {
            _store.Save(_items.Select(item => item.ToSaved()));
        }
        catch (Exception)
        {
            SetStatus("Couldn't save the watchlist file.");
        }
    }

    private void Manage_Click(object sender, RoutedEventArgs e)
    {
        if (_manage is not null)
        {
            _manage.Activate();
            return;
        }

        _manage = new ManageWindow(_items, _store.FilePath, OnPortfolioEdited)
        {
            Owner = this,
            WindowStartupLocation = WindowStartupLocation.Manual
        };
        PositionManage(_manage);
        _manage.Closed += (_, _) => _manage = null;
        _manage.Show();
    }

    private void PauseButton_Click(object sender, RoutedEventArgs e) => SetPaused(!_manualPaused);

    private void PauseMenu_Click(object sender, RoutedEventArgs e) => SetPaused(PauseMenuItem.IsChecked);

    private void SetPaused(bool paused)
    {
        _manualPaused = paused;
        string label = paused ? "Resume" : "Pause";
        PauseButton.Content = label;
        VerticalPauseButton.Content = label;
        PauseMenuItem.IsChecked = paused;
        _lastStamp = 0;
    }

    private void SetStatus(string text)
    {
        StatusText.Text = text;
        HorizontalStatusText.Text = text;
    }

    private void PlaceWindow()
    {
        if (HorizontalScrolling)
            DisplayPlacement.DockTop(this, BarHeight);
        else
            DisplayPlacement.DockRight(this, StripWidth);
    }

    private void PositionManage(Window manage)
    {
        if (HorizontalScrolling)
        {
            manage.Left = Left + Math.Max(16, (Width - manage.Width) / 2);
            double top = Top + Height + 12;
            double screenBottom = SystemParameters.PrimaryScreenHeight;
            if (top + manage.Height > screenBottom - 8)
                top = Math.Max(8, screenBottom - manage.Height - 8);
            manage.Top = top;
            return;
        }

        double left = Left - manage.Width - 12;
        manage.Left = left < 8 ? 8 : left;
        double available = Math.Max(8, SystemParameters.PrimaryScreenHeight - manage.Height - 8);
        manage.Top = Math.Min(available, Top + 24);
    }

    private static void OnHorizontalScrollingChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is MainWindow window && !Equals(args.NewValue, args.OldValue))
            window.ApplyLayout();
    }

    private void ApplyLayout()
    {
        bool horizontal = HorizontalScrolling;
        HorizontalChrome.Visibility = horizontal ? Visibility.Visible : Visibility.Collapsed;
        VerticalChrome.Visibility = horizontal ? Visibility.Collapsed : Visibility.Visible;

        var factory = new FrameworkElementFactory(typeof(StackPanel));
        factory.SetValue(StackPanel.OrientationProperty, horizontal ? Orientation.Horizontal : Orientation.Vertical);
        StripItems.ItemsPanel = new ItemsPanelTemplate(factory);

        _offset = 0;
        _lastStamp = 0;
        if (_shift is not null)
        {
            _shift.X = 0;
            _shift.Y = 0;
        }

        if (_sourceReady)
            PlaceWindow();

        RebuildStrip();
        PositionAlerts();
        if (_manage is not null)
            PositionManage(_manage);
    }

    private void TopmostMenu_Click(object sender, RoutedEventArgs e) => Topmost = TopmostMenuItem.IsChecked;

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        _hasUpdate = false;
        _ = RefreshAsync();
    }

    private void Exit_Click(object sender, RoutedEventArgs e) => Close();
}
