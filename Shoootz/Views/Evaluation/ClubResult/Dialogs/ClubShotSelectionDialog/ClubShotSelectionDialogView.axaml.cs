using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Shoootz.ViewModels.Evaluation.ClubResult.Dialogs.ClubShotSelectionDialog;

namespace Shoootz.Views.Evaluation.ClubResult.Dialogs.ClubShotSelectionDialog;

/// <inheritdoc/>
public partial class ClubShotSelectionDialogView : UserControl
{
    public ClubShotSelectionDialogView()
    {
        InitializeComponent();
        DaysScrollViewer.AddHandler(PointerPressedEvent, OnRowPointerPressed, RoutingStrategies.Tunnel);
    }

    private static bool ToggleRow(object? source)
    {
        if ((source as Control)?.DataContext is not CompetitionRowViewModel row)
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
