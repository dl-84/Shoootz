using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Shoootz.Common.Services.Dialog;

namespace Shoootz.Common.Views;

public class MainWindowBase : Window
{
    protected MainWindowBase()
    {
        Closing += OnClosing;
    }

    public bool AllowClose { get; set; }

    private async Task HandleExitRequestAsync()
    {
        bool? runInBackground = await DialogService.ShowExitAppDialogAsync(this);

        switch (runInBackground)
        {
            case true:
                Hide();
                break;

            case false:
                AllowClose = true;
                (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown();
                break;
        }
    }

    private void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (AllowClose)
        {
            return;
        }

        e.Cancel = true;
        _ = HandleExitRequestAsync();
    }
}
