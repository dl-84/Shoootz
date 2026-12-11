using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Shoootz.ViewModels.Evaluation.ShooterResult.Dialogs.ShotSelectionDialog;

namespace Shoootz.Views.Evaluation.ShooterResult.Dialogs.ShotSelectionDialog;

/// <inheritdoc/>
public partial class ShotSelectionDialogView : UserControl
{
    public ShotSelectionDialogView()
    {
        InitializeComponent();
        DaysScrollViewer.AddHandler(PointerPressedEvent, OnRowPointerPressed, RoutingStrategies.Tunnel);
    }

    private static bool ToggleRow(object? source)
    {
        if ((source as Control)?.DataContext is not ShotDisciplineRowViewModel row)
        {
            return false;
        }

        row.IsSelected = !row.IsSelected;
        return true;
    }

    private void OnRowPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!ToggleRow(e.Source))
        {
            return;
        }

        e.Handled = true;
    }
}
