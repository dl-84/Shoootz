using System;
using System.ComponentModel;
using Shoootz.Common.ViewModels.Base;

namespace Shoootz.Common.ViewModels.Interface;

public interface INavigationHost : INotifyPropertyChanged
{
    Enum CurrentNavigationPageType { get; }

    ViewModelBase CurrentPage { get; }

    void NavigateTo(Enum pageType);
}
