using Avalonia.Controls;
using Shoootz.Common.Views;

namespace Shoootz.Bridge.TCP.Views;

/// <inheritdoc/>
public partial class MainWindow : MainWindowBase
{
    public MainWindow()
    {
        InitializeComponent();
    }

    protected override ListBox NavigationList => NavList;
}
