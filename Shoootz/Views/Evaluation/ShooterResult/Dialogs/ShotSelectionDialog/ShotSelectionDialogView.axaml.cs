using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Shoootz.ViewModels.Evaluation.ShooterResult.Dialogs.ShotSelectionDialog;

namespace Shoootz.Views.Evaluation.ShooterResult.Dialogs.ShotSelectionDialog;

/// <inheritdoc/>
public partial class ShotSelectionDialogView : UserControl
{
    public ShotSelectionDialogView()
    {
        InitializeComponent();
        DaysListBox.AddHandler(PointerPressedEvent, OnRowPointerPressed, RoutingStrategies.Tunnel);
    }

    private void OnRowPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if ((e.Source as Visual)?.FindAncestorOfType<CheckBox>(true) is not null)
        {
            return;
        }

        if ((e.Source as Visual)?.FindAncestorOfType<ListBoxItem>() is not { DataContext: ShotDayRowViewModel row })
        {
            return;
        }

        row.IsSelected = !row.IsSelected;
        e.Handled = true;
    }
}
