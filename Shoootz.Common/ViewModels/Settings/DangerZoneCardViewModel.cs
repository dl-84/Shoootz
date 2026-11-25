using System;
using System.Diagnostics;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using SettingsStore;
using SettingsStore.Services;
using SettingsStore.Types;

namespace Shoootz.Common.ViewModels.Settings;

/// <inheritdoc/>
public partial class DangerZoneCardViewModel<TSettings> : DangerZoneCardViewModelBase
{
    private readonly Func<Task<string?>>? _additionalDeleteFolderCleanup;

    private readonly ISettingsStore<TSettings> _settingsStore;

    public DangerZoneCardViewModel(
        ISettingsStore<TSettings> settingsStore,
        Func<Task<string?>>? additionalDeleteFolderCleanup = null
    )
    {
        _additionalDeleteFolderCleanup = additionalDeleteFolderCleanup;
        _settingsStore = settingsStore;
    }

    public override bool HasAdditionalDeleteFolderCleanup => _additionalDeleteFolderCleanup is not null;

    public override void ExecuteDeleteSettingsFile()
    {
        _settingsStore.DeleteFile();
    }

    public override async Task ExecuteDeleteSettingsFolderAsync()
    {
        RaiseDeleteAllStarted();

        string? error = _additionalDeleteFolderCleanup is null ? null : await _additionalDeleteFolderCleanup();

        if (error is not null)
        {
            RaiseDeleteAllCompleted(false, error);
            return;
        }

        _settingsStore.DeleteFolder();
        RaiseDeleteAllCompleted(true, null);
    }

    [RelayCommand]
    private static void OpenSettingsFolder()
    {
        Process.Start(new ProcessStartInfo { FileName = PathService.AppDataBase, UseShellExecute = true });
    }

    [RelayCommand]
    private void DeleteSettingsFile()
    {
        RaiseDeleteSettingsFileRequested();
    }

    [RelayCommand]
    private void DeleteSettingsFolder()
    {
        RaiseDeleteSettingsFolderRequested();
    }

    [RelayCommand]
    private void ShowSettingsContent()
    {
        switch (_settingsStore.ReadRaw())
        {
            case string content:
                RaiseSettingsContentRequested(content);
                break;
            case SettingsError error:
                RaiseReadSettingsFileFailed(error.Message);
                break;
        }
    }
}
