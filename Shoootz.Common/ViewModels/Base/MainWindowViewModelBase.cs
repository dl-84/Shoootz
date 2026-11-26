using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using SettingsStore;
using SettingsStore.Types;
using Shoootz.Common.Services.Dialog;
using Shoootz.Common.ViewModels.Error;
using Shoootz.Common.ViewModels.Interface;

namespace Shoootz.Common.ViewModels.Base;

public abstract partial class MainWindowViewModelBase<TPage, TSettings>(ISettingsStore<TSettings> settingsStore)
    : ViewModelBase,
        IDialogHost,
        INavigationHost
    where TPage : struct, Enum
    where TSettings : class, new()
{
    Enum INavigationHost.CurrentNavigationPageType => CurrentNavigationPageType;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNavbarEnabled))]
    public partial ViewModelBase CurrentPage { get; set; } = null!;

    [ObservableProperty]
    public partial bool IsDialogOpen { get; set; }

    public bool IsNavbarEnabled => CurrentPage is not SettingsErrorViewModel<TSettings>;

    [ObservableProperty]
    protected partial TPage CurrentNavigationPageType { get; set; }

    public void NavigateTo(TPage pageType)
    {
        ViewModelBase? next = CreateView(pageType);

        if (next is null)
        {
            return;
        }

        ViewModelBase previous = CurrentPage;
        CurrentPage = next;
        CurrentNavigationPageType = pageType;

        if (!ReferenceEquals(previous, CurrentPage) && previous is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }

    void INavigationHost.NavigateTo(Enum pageType)
    {
        NavigateTo((TPage)pageType);
    }

    public void RedirectToSettingsError(List<SettingsError> settingsErrors, string settings)
    {
        CurrentPage = new SettingsErrorViewModel<TSettings>(settingsStore)
        {
            EditorContent = settings,
            ErrorMessages = settingsErrors.Select(settingsError => settingsError.Message).ToList(),
        };
    }

    protected abstract ViewModelBase? CreateView(TPage pageType);
}
