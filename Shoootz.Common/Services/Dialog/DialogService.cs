using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Controls.ContentDialog;
using Controls.InfoDialog;
using Controls.InfoDialog.Enum;
using Controls.WaitingDialog;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;

namespace Shoootz.Common.Services.Dialog;

public static class DialogService
{
    public static async Task<string?> RunWithWaitingDialogAsync(
        Visual visual,
        string waitingTitle,
        string waitingMessage,
        Func<Task<string?>> operation
    )
    {
        if (TopLevel.GetTopLevel(visual) is not Window window)
        {
            return null;
        }

        IDialogHost? dialogHost = window.DataContext as IDialogHost;
        WaitingDialog waitingDialog = new() { DialogTitle = waitingTitle, Message = waitingMessage };
        string? errorMessage;

        try
        {
            dialogHost?.IsDialogOpen = true;
            _ = waitingDialog.ShowDialog(window);

            errorMessage = await operation();
        }
        finally
        {
            waitingDialog.Close();
            dialogHost?.IsDialogOpen = false;
        }

        if (errorMessage is not null)
        {
            await ShowErrorDialogAsync(window, errorMessage);
        }

        return errorMessage;
    }

    public static async Task ShowAsync(Visual visual, Func<Window, Task> showDialog)
    {
        await ShowAsync<object?>(visual, async w =>
        {
            await showDialog(w);
            return null;
        });
    }

    public static async Task<TResult?> ShowAsync<TResult>(Visual visual, Func<Window, Task<TResult>> showDialog)
    {
        if (TopLevel.GetTopLevel(visual) is not Window window)
        {
            return default;
        }

        IDialogHost? dialogHost = window.DataContext as IDialogHost;

        try
        {
            dialogHost?.IsDialogOpen = true;

            return await showDialog(window);
        }
        finally
        {
            dialogHost?.IsDialogOpen = false;
        }
    }

    public static async Task<bool> ShowConfirmDialogAsync(
        Visual visual,
        string title,
        string message,
        string submitText,
        Geometry? submitIcon,
        bool isDanger = false
    )
    {
        bool? result = await ShowAsync(visual, dialogWindow =>
            new ContentDialog
            {
                DialogContent = new TextBlock
                {
                    MaxWidth = 360,
                    Text = message,
                    TextWrapping = TextWrapping.Wrap,
                },
                DialogTitle = title,
                IsDanger = isDanger,
                SizeToContent = SizeToContent.WidthAndHeight,
                SubmitIcon = submitIcon,
                SubmitText = submitText,
            }.ShowDialog<bool?>(dialogWindow)
        );

        return result == true;
    }

    public static async Task<bool> ShowDbStatusDialogAsync(Visual visual, bool isUpdate)
    {
        string title = LocalizationService.Instance[
            isUpdate ? Messages.DbPendingMigrationsTitle : Messages.DbNotInitializedDialogTitle
        ];

        string message = LocalizationService.Instance[
            isUpdate ? Messages.DbPendingMigrations : Messages.DbNotInitializedDialogMessage
        ];

        string submitText = LocalizationService.Instance[isUpdate ? Messages.ApplyDbUpdate : Messages.InitializeDb];
        Geometry? submitIcon =
            Application.Current?.FindResource(isUpdate ? "RefreshCwOutlineIcon" : "DatabaseOutlineIcon") as Geometry;

        return await ShowConfirmDialogAsync(visual, title, message, submitText, submitIcon);
    }

    public static async Task<bool> ShowDeleteConfirmDialogAsync(
        Visual visual,
        string title,
        object message,
        Control? optionRow = null
    )
    {
        Control messageControl =
            message as Control ?? new TextBlock { Text = message.ToString(), TextWrapping = TextWrapping.Wrap };

        StackPanel content = new()
        {
            Children =
            {
                new Grid { Children = { messageControl }, Classes = { "settings-row" } },
            },
            Width = 720,
        };

        if (optionRow is not null)
        {
            content.Children.Add(new Border { Classes = { "settings-row-divider" } });
            content.Children.Add(optionRow);
        }

        content.Children.Add(new Border { Classes = { "settings-row-divider" }, Margin = new Thickness(0, 24, 0, 0) });

        bool? result = await ShowAsync(visual, dialogWindow =>
            new ContentDialog
            {
                DialogContent = content,
                DialogTitle = title,
                IsDanger = true,
                SizeToContent = SizeToContent.WidthAndHeight,
                SubmitIcon = Application.Current?.FindResource("TrashOutlineIcon") as Geometry,
                SubmitText = LocalizationService.Instance[nameof(Messages.Delete)],
            }.ShowDialog<bool?>(dialogWindow)
        );

        return result == true;
    }

    public static async Task ShowErrorDialogAsync(Visual visual, string message)
    {
        await ShowAsync(visual, dialogWindow =>
            new InfoDialog
            {
                DialogTitle = LocalizationService.Instance[nameof(Messages.Error)],
                IconType = IconType.Error,
                Message = message,
            }.ShowDialog(dialogWindow)
        );
    }

    public static async Task<bool?> ShowExitAppDialogAsync(Window window)
    {
        return await ShowAsync(window, dialogWindow =>
        {
            ContentDialog dialog = new()
            {
                DialogContent = new TextBlock
                {
                    Text = LocalizationService.Instance[nameof(Messages.ExitAppMessage)],
                    TextWrapping = TextWrapping.NoWrap,
                },
                DialogTitle = string.Format(LocalizationService.Instance[nameof(Messages.ExitAppTitle)], window.Title),
                IsDanger = true,
                SecondaryIcon = Application.Current?.FindResource("Minimize2OutlineIcon") as Geometry,
                SecondaryText = LocalizationService.Instance[nameof(Messages.RunInBackground)],
                SizeToContent = SizeToContent.WidthAndHeight,
                SubmitIcon = Application.Current?.FindResource("PowerOutlineIcon") as Geometry,
                SubmitText = LocalizationService.Instance[nameof(Messages.Exit)],
            };
            dialog.SecondaryRequested += (_, _) => dialog.Close(false);

            return dialog.ShowDialog<bool?>(dialogWindow);
        });
    }

    public static async Task ShowInfoDialogAsync(Visual visual, string title, string message)
    {
        await ShowAsync(visual, dialogWindow =>
            new InfoDialog
            {
                DialogTitle = title,
                IconType = IconType.Info,
                Message = message,
            }.ShowDialog(dialogWindow)
        );
    }

    public static async Task<bool> ShowUnsavedChangesDialogAsync(Window window)
    {
        bool? result = await ShowAsync(window, dialogWindow =>
            new ContentDialog
            {
                DialogContent = new TextBlock
                {
                    Text = LocalizationService.Instance[nameof(Messages.UnsavedChangesMessage)],
                    TextWrapping = TextWrapping.NoWrap,
                },
                DialogTitle = LocalizationService.Instance[nameof(Messages.UnsavedChangesTitle)],
                IsDanger = true,
                SizeToContent = SizeToContent.WidthAndHeight,
                SubmitIcon = Application.Current?.FindResource("LogOutOutlineIcon") as Geometry,
                SubmitText = LocalizationService.Instance[nameof(Messages.Leave)],
            }.ShowDialog<bool?>(dialogWindow)
        );

        return result is true;
    }
}
