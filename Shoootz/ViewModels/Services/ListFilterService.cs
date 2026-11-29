using System.Collections.Generic;
using System.Linq;
using Avalonia.Collections;
using CommunityToolkit.Mvvm.ComponentModel;
using Shoootz.Common.ViewModels;
using Shoootz.Common.ViewModels.Base;

namespace Shoootz.ViewModels.Services;

internal abstract partial class ListFilterService<TItem> : ViewModelBase
{
    private readonly List<TItem> _allItems = [];

    public bool HasSearchText => !string.IsNullOrEmpty(SearchText);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSearchText))]
    public partial string? SearchText { get; set; }

    protected IReadOnlyList<TItem> AllItems => _allItems;

    protected AvaloniaList<TItem> Items { get; } = [];

    protected abstract bool Matches(TItem item, string searchText);

    protected void SetItems(IEnumerable<TItem> items)
    {
        _allItems.Clear();
        _allItems.AddRange(items);
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        IEnumerable<TItem> filtered = string.IsNullOrWhiteSpace(SearchText)
            ? _allItems
            : _allItems.Where(item => Matches(item, SearchText));

        // AvaloniaList raises one Reset and one Add event here instead of one event per item.
        Items.Clear();
        Items.AddRange(filtered);
    }

    partial void OnSearchTextChanged(string? value)
    {
        ApplyFilter();
    }
}
