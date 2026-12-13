using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace Shoootz.Common.Services.Localization;

internal class LocalizationSourceAdapter : INotifyPropertyChanged
{
    private static readonly Dictionary<(string Key, bool ToUpper), LocalizationSourceAdapter> Adapters = [];

    private readonly bool _toUpper;

    private LocalizationSourceAdapter(string key, bool toUpper)
    {
        Value = key;
        _toUpper = toUpper;
        LocalizationService.Instance.LanguageChanged += OnLanguageChanged;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Value
    {
        get
        {
            string value = LocalizationService.Instance[field];
            return _toUpper ? value.ToUpperInvariant() : value;
        }
    }

    public static LocalizationSourceAdapter Get(string key, bool toUpper)
    {
        if (!Adapters.TryGetValue((key, toUpper), out LocalizationSourceAdapter? adapter))
        {
            adapter = new LocalizationSourceAdapter(key, toUpper);
            Adapters.Add((key, toUpper), adapter);
        }

        return adapter;
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
    }
}
