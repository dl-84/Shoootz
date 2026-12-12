using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Shoootz.Views.Data.Clubs.Dialogs.ClubEditDialog;

/// <inheritdoc/>
public partial class ClubEditDialogView : UserControl
{
    public ClubEditDialogView()
    {
        InitializeComponent();

        Loaded += OnLoaded;
        NameField.TextChanged += OnNameTextChanged;
    }

    internal event EventHandler? ValidityChanged;

    internal string ClubName => NameField.Text ?? string.Empty;

    internal string? ClubNumber => NumberField.Text;

    internal bool IsValid => !string.IsNullOrWhiteSpace(NameField.Text);

    internal void LoadClub(string name, string? number)
    {
        NameField.Text = name;
        NumberField.Text = number;
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        NameField.Focus(NavigationMethod.Tab);
        NameField.CaretIndex = NameField.Text?.Length ?? 0;
    }

    private void OnNameTextChanged(object? sender, TextChangedEventArgs e)
    {
        ValidityChanged?.Invoke(this, EventArgs.Empty);
    }
}
