using System;
using System.Diagnostics;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Shoootz.Common.Services.App;
using Shoootz.Common.Services.Settings;

namespace Shoootz.Common.ViewModels.Settings;

/// <inheritdoc/>
public partial class DangerZoneCardViewModel<TSettings> : DangerZoneCardViewModelBase
{
    private readonly Func<Task<string?>>? _additionalDeleteFolderCleanup;

    private readonly ISettingsWriter<TSettings> _settingsWriter;

    public DangerZoneCardViewModel(
        ISettingsWriter<TSettings> settingsWriter,
        Func<Task<string?>>? additionalDeleteFolderCleanup = null
    )
    {
        _additionalDeleteFolderCleanup = additionalDeleteFolderCleanup;
        _settingsWriter = settingsWriter;
    }

    public override bool HasAdditionalDeleteFolderCleanup => _additionalDeleteFolderCleanup is not null;

    public override void ExecuteDeleteSettingsFile()
    {
        _settingsWriter.DeleteSettingsFile();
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

        _settingsWriter.DeleteSettingsFolder();
        RaiseDeleteAllCompleted(true, null);
    }

    [RelayCommand]
    private static void OpenSettingsFolder()
    {
        Process.Start(new ProcessStartInfo { FileName = AppPath.AppDataBase, UseShellExecute = true });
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
        SettingsReader.Read.Match(
            RaiseSettingsContentRequested,
            error => RaiseReadSettingsFileFailed(error.Value.Message)
        );
    }
}
