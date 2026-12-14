using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Collections;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Shoootz.Common.ViewModels.Base;

namespace Shoootz.ViewModels.Services;

internal abstract partial class ListFilterService<TItem> : ViewModelBase
{
    private const int FilterDelayMilliseconds = 250;

    private readonly List<TItem> _allItems = [];

    private readonly DispatcherTimer _filterTimer = new()
    {
        Interval = TimeSpan.FromMilliseconds(FilterDelayMilliseconds),
    };

    private int _runningLoads;

    protected ListFilterService()
    {
        _filterTimer.Tick += OnFilterTimerTick;
    }

    public bool HasSearchText => !string.IsNullOrEmpty(SearchText);

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSearchText))]
    public partial string? SearchText { get; set; }

    protected IReadOnlyList<TItem> AllItems => _allItems;

    protected AvaloniaList<TItem> Items { get; } = [];

    protected abstract bool Matches(TItem item, string searchText);

    protected virtual void OnSearchApplied() { }

    protected void SetItems(IEnumerable<TItem> items)
    {
        _allItems.Clear();
        _allItems.AddRange(items);
        ApplyFilter();
    }

    protected async Task<TResult> TrackLoadingAsync<TResult>(Task<TResult> load)
    {
        IsLoading = ++_runningLoads > 0;

        try
        {
            return await load;
        }
        finally
        {
            IsLoading = --_runningLoads > 0;
        }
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

    private void ApplySearch()
    {
        _filterTimer.Stop();
        ApplyFilter();
        OnSearchApplied();
    }

    private void OnFilterTimerTick(object? sender, EventArgs e) => ApplySearch();

    partial void OnSearchTextChanged(string? value)
    {
        // Restarted on every key, the list is filtered once typing pauses.
        _filterTimer.Stop();

        if (string.IsNullOrWhiteSpace(value))
        {
            ApplySearch();
        }
        else
        {
            _filterTimer.Start();
        }
    }
}
