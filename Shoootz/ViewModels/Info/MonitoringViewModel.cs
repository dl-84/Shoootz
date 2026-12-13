using System;
using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Shoootz.Common.ViewModels.Base;
using Shoootz.Models.Error;
using Shoootz.Models.Udp;
using Shoootz.Services.Data;

namespace Shoootz.ViewModels.Info;

internal partial class MonitoringViewModel : ViewModelBase, IDisposable
{
    private readonly IDataProcessor _dataProcessor;

    private readonly DispatcherTimer _refreshTimer;

    [ObservableProperty]
    private int _incorrectNumberOfObjects;

    [ObservableProperty]
    private int _missingShooterData;

    [ObservableProperty]
    private int _notTypeOfShot;

    [ObservableProperty]
    private int _parsedShots;

    [ObservableProperty]
    private int _parsedShotErrors;

    [ObservableProperty]
    private int _receivedShots;

    [ObservableProperty]
    private int _savedShots;

    [ObservableProperty]
    private int _savedShotErrors;

    [ObservableProperty]
    private int _warmupShots;

    public MonitoringViewModel(IDataProcessor dataProcessor)
    {
        _dataProcessor = dataProcessor;

        foreach (UdpRawModel entry in _dataProcessor.RawLogEntries)
        {
            Logs.Insert(0, entry);
        }

        _dataProcessor.RawDataLogged += OnRawDataLogged;

        OnTimerTick(this, EventArgs.Empty);

        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _refreshTimer.Tick += OnTimerTick;
        _refreshTimer.Start();
    }

    public ObservableCollection<UdpRawModel> Logs { get; } = [];

    public void Dispose()
    {
        _refreshTimer.Stop();
        _refreshTimer.Tick -= OnTimerTick;
        _dataProcessor.RawDataLogged -= OnRawDataLogged;
    }

    private void AddLogEntry(UdpRawModel entry)
    {
        Logs.Insert(0, entry);

        if (Logs.Count > DataProcessor.MaxRawLogEntries)
        {
            Logs.RemoveAt(Logs.Count - 1);
        }
    }

    private void OnRawDataLogged(object? sender, UdpRawModel entry)
    {
        Dispatcher.UIThread.Post(() => AddLogEntry(entry));
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        IncorrectNumberOfObjects = _dataProcessor.GetCount(ShotCategoryType.IncorrectNumberOfObjects);
        MissingShooterData = _dataProcessor.GetCount(ShotCategoryType.HasMissingShooterData);
        NotTypeOfShot = _dataProcessor.GetCount(ShotCategoryType.IsNotTypeOfShot);
        ParsedShots = _dataProcessor.GetCount(ShotCategoryType.ParsedSuccess);
        ParsedShotErrors =
            _dataProcessor.GetCount(ShotCategoryType.Exception)
            + _dataProcessor.GetCount(ShotCategoryType.MessageIsNull);
        ReceivedShots = _dataProcessor.GetCount(ShotCategoryType.Received);
        SavedShots = _dataProcessor.GetCount(ShotCategoryType.SavedSuccess);
        SavedShotErrors = _dataProcessor.GetCount(ShotCategoryType.SavedError);
        WarmupShots = _dataProcessor.GetCount(ShotCategoryType.IsWarmup);
    }
}
