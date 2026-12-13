using System.Text.Json;
using System.Threading.Tasks;
using Avalonia.Controls;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Dialog;
using Shoootz.Common.Services.Localization;
using Shoootz.Models.Udp;

namespace Shoootz.Views.Info;

/// <inheritdoc/>
public partial class MonitoringView : UserControl
{
    public MonitoringView()
    {
        InitializeComponent();
    }

    private static string PrettyPrintJson(string raw)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(raw);
            return JsonSerializer.Serialize(document.RootElement, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (JsonException)
        {
            return raw;
        }
    }

    private void OnLogEntrySelected(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is not ListBox { SelectedItem: UdpRawModel entry } listBox)
        {
            return;
        }

        listBox.SelectedItem = null;
        _ = OpenRawDataDialogAsync(entry);
    }

    private async Task OpenRawDataDialogAsync(UdpRawModel entry)
    {
        string prettyJson = PrettyPrintJson(entry.RawData);

        await DialogService.ShowJsonDialogAsync(
            this,
            $"{LocalizationService.Instance[nameof(Messages.MonitoringRawTitle)]} – {entry.Timestamp:HH:mm:ss.fff}",
            prettyJson
        );
    }
}
