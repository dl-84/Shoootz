using System;
using System.ComponentModel;

namespace Shoootz.Common.ViewModels;

public interface INavigationHost : INotifyPropertyChanged
{
    Enum CurrentNavigationPageType { get; }

    ViewModelBase CurrentPage { get; }

    void NavigateTo(Enum pageType);
}
