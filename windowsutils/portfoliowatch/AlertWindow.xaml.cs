using System.Windows;

namespace PortfolioWatch;

public partial class AlertWindow : Window
{
    public AlertWindow(string symbol, string targetPrice, string lastPrice)
    {
        InitializeComponent();
        Symbol = symbol;
        SymbolText.Text = symbol;
        DetailText.Text = "Reached " + targetPrice;
        LastText.Text = "Last price " + lastPrice;
    }

    public string Symbol { get; }

    private void Dismiss_Click(object sender, RoutedEventArgs e) => Close();
}
