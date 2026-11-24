using System;
using System.Collections.Generic;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;
using Shoootz.Common.Views;

namespace Shoootz.Common;

public class AppBase : Application
{
    private IClassicDesktopStyleApplicationLifetime? _desktop;

    private MainWindowBase? _mainWindow;

    protected void InitMainWindow(MainWindowBase mainWindow, bool startMinimized)
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _desktop = desktop;
            _mainWindow = mainWindow;
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            desktop.MainWindow = _mainWindow;

            if (startMinimized)
            {
                _mainWindow.Opened += OnMainWindowOpenedWhileStartingMinimized;
            }
        }

        InitTrayMenu();
    }

    protected void OnTrayExitClicked(object? sender, EventArgs e)
    {
        if (_mainWindow is not null)
        {
            _mainWindow.AllowClose = true;
            _mainWindow.Close();
        }

        _desktop?.Shutdown();
    }

    protected void OnTrayIconClicked(object? sender, EventArgs e)
    {
        ShowMainWindow();
    }

    protected void OnTrayShowClicked(object? sender, EventArgs e)
    {
        ShowMainWindow();
    }

    private void InitTrayMenu()
    {
        TrayIcon? trayIcon = TrayIcon.GetIcons(this)?[0];

        if (trayIcon is null)
        {
            return;
        }

        IList<NativeMenuItemBase>? items = trayIcon.Menu?.Items;

        if (items is not [NativeMenuItem headerMenuItem, _, NativeMenuItem showMenuItem, NativeMenuItem exitMenuItem])
        {
            return;
        }

        AssemblyName? appAssemblyName = Assembly.GetEntryAssembly()?.GetName();
        string version = appAssemblyName?.Version?.ToString(3) ?? "n/a";
        string appName = _mainWindow?.Title ?? appAssemblyName?.Name ?? "n/a";

        headerMenuItem.Header = $"{appName} - {version}";
        showMenuItem.Header = LocalizationService.Instance[nameof(Messages.Show)];
        exitMenuItem.Header = LocalizationService.Instance[nameof(Messages.Exit)];
    }

    private void OnMainWindowOpenedWhileStartingMinimized(object? sender, EventArgs e)
    {
        if (_mainWindow is null)
        {
            return;
        }

        _mainWindow.Opened -= OnMainWindowOpenedWhileStartingMinimized;
        _mainWindow.Hide();
    }

    private void ShowMainWindow()
    {
        if (_mainWindow is null)
        {
            return;
        }

        _mainWindow.Show();
        _mainWindow.WindowState = WindowState.Normal;
        _mainWindow.Activate();
    }
}
