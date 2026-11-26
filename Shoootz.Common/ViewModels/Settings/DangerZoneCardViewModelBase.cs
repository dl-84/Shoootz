using System;
using System.Threading.Tasks;
using Shoootz.Common.ViewModels.Base;

namespace Shoootz.Common.ViewModels.Settings;

public abstract class DangerZoneCardViewModelBase : ViewModelBase
{
    public event Action? DeleteSettingsFileRequested;

    public event Action? DeleteSettingsFolderRequested;

    public event Action<string>? ReadSettingsFileFailed;

    public event Action<string>? SettingsContentRequested;

    public abstract bool HasAdditionalDeleteFolderCleanup { get; }

    public abstract void ExecuteDeleteSettingsFile();

    public abstract Task<string?> ExecuteDeleteSettingsFolderAsync();

    protected void RaiseDeleteSettingsFileRequested() => DeleteSettingsFileRequested?.Invoke();

    protected void RaiseDeleteSettingsFolderRequested() => DeleteSettingsFolderRequested?.Invoke();

    protected void RaiseReadSettingsFileFailed(string message) => ReadSettingsFileFailed?.Invoke(message);

    protected void RaiseSettingsContentRequested(string content) => SettingsContentRequested?.Invoke(content);
}
