using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SettingsStore;
using SettingsStore.Services;
using SettingsStore.Types;
using Shoootz.Common.ViewModels.Base;

namespace Shoootz.Common.ViewModels.Error;

/// <inheritdoc/>
public partial class SettingsErrorViewModel<TSettings>(ISettingsStore<TSettings> settingsStore) : ViewModelBase
    where TSettings : class, new()
{
    [ObservableProperty]
    public partial string EditorContent { get; set; } = string.Empty;

    [ObservableProperty]
    public partial List<string> ErrorMessages { get; set; } = [];

    [ObservableProperty]
    public partial bool IsSaved { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowOriginalErrors))]
    [NotifyPropertyChangedFor(nameof(ShowValidationError))]
    public partial bool IsValid { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowOriginalErrors))]
    [NotifyPropertyChangedFor(nameof(ShowValidationError))]
    public partial string? ValidationError { get; set; }

    public bool ShowOriginalErrors => ValidationError == null;

    public bool ShowValidationError => ValidationError != null;

    [RelayCommand]
    private static void Restart()
    {
        Process.Start(new ProcessStartInfo { FileName = Environment.ProcessPath!, UseShellExecute = true });
        Environment.Exit(0);
    }

    partial void OnEditorContentChanged(string value)
    {
        IsValid = false;
        IsSaved = false;
        ValidationError = null;
    }

    [RelayCommand]
    private void Save()
    {
        settingsStore.SaveRaw(EditorContent);
        IsSaved = true;
    }

    [RelayCommand]
    private void Validate()
    {
        switch (ValidationService.Run<TSettings>(EditorContent))
        {
            case TSettings:
                IsValid = true;
                break;
            case List<SettingsError> errors:
                ErrorMessages = errors.Select(settingsError => settingsError.Message).ToList();
                break;
        }
    }
}
