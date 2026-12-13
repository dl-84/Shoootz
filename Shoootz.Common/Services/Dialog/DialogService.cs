using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Controls.ContentDialog;
using Controls.InfoDialog;
using Controls.InfoDialog.Enum;
using Controls.JsonEditor;
using Controls.WaitingDialog;
using Shoootz.Common.Constants;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;

namespace Shoootz.Common.Services.Dialog;

public static class DialogService
{
    private const int WaitingDialogMinimumDurationMilliseconds = 1000;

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

            Task<string?> operationTask = operation();
            await Task.Delay(WaitingDialogMinimumDurationMilliseconds);
            errorMessage = await operationTask;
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
                DialogContent = CreateMessageContent(message),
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
            isUpdate ? nameof(Messages.DbPendingMigrationsTitle) : nameof(Messages.DbNotInitializedDialogTitle)
        ];

        string message = LocalizationService.Instance[
            isUpdate ? nameof(Messages.DbPendingMigrations) : nameof(Messages.DbNotInitializedDialogMessage)
        ];

        string submitText = LocalizationService.Instance[
            isUpdate ? nameof(Messages.ApplyDbUpdate) : nameof(Messages.InitializeDb)
        ];
        Geometry? submitIcon =
            Application.Current?.FindResource(isUpdate ? IconKeys.RefreshCw : IconKeys.Database) as Geometry;

        return await ShowConfirmDialogAsync(visual, title, message, submitText, submitIcon);
    }

    public static async Task<bool> ShowDeleteConfirmDialogAsync(
        Visual visual,
        string title,
        object message,
        Control? optionRow = null
    )
    {
        StackPanel content = CreateMessageContent(message);

        if (optionRow is not null)
        {
            content.Children.Add(new Border { Classes = { "settings-row-divider" } });
            content.Children.Add(optionRow);
        }

        bool? result = await ShowAsync(visual, dialogWindow =>
            new ContentDialog
            {
                DialogContent = content,
                DialogTitle = title,
                IsDanger = true,
                SizeToContent = SizeToContent.WidthAndHeight,
                SubmitIcon = Application.Current?.FindResource(IconKeys.Trash) as Geometry,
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
                CloseText = LocalizationService.Instance[nameof(Messages.Ok)],
                CopiedToolTip = LocalizationService.Instance[nameof(Messages.Copied)],
                CopyToolTip = LocalizationService.Instance[nameof(Messages.CopyToClipboard)],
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
                DialogContent = CreateMessageContent(LocalizationService.Instance[nameof(Messages.ExitAppMessage)]),
                DialogTitle = string.Format(LocalizationService.Instance[nameof(Messages.ExitAppTitle)], window.Title),
                IsDanger = true,
                SecondaryIcon = Application.Current?.FindResource(IconKeys.Minimize) as Geometry,
                SecondaryText = LocalizationService.Instance[nameof(Messages.RunInBackground)],
                SizeToContent = SizeToContent.WidthAndHeight,
                SubmitIcon = Application.Current?.FindResource(IconKeys.Power) as Geometry,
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
                CloseText = LocalizationService.Instance[nameof(Messages.Ok)],
                DialogTitle = title,
                IconType = IconType.Info,
                Message = message,
            }.ShowDialog(dialogWindow)
        );
    }

    public static async Task ShowJsonDialogAsync(Visual visual, string title, string json)
    {
        await ShowAsync(visual, dialogWindow =>
            new ContentDialog
            {
                CopiedToolTip = LocalizationService.Instance[nameof(Messages.Copied)],
                CopyText = json,
                CopyToolTip = LocalizationService.Instance[nameof(Messages.CopyToClipboard)],
                DialogContent = new JsonEditorControl { IsReadOnly = true, Text = json },
                DialogTitle = title,
                Height = Math.Min(DialogSizes.JsonHeight, dialogWindow.ClientSize.Height - DialogSizes.JsonMargin),
                SubmitText = LocalizationService.Instance[nameof(Messages.Close)],
                Width = Math.Min(DialogSizes.JsonWidth, dialogWindow.ClientSize.Width - DialogSizes.JsonMargin),
            }.ShowDialog(dialogWindow)
        );
    }

    public static async Task<bool> ShowUnsavedChangesDialogAsync(Window window)
    {
        bool? result = await ShowAsync(window, dialogWindow =>
            new ContentDialog
            {
                DialogContent = CreateMessageContent(
                    LocalizationService.Instance[nameof(Messages.UnsavedChangesMessage)]
                ),
                DialogTitle = LocalizationService.Instance[nameof(Messages.UnsavedChangesTitle)],
                IsDanger = true,
                SizeToContent = SizeToContent.WidthAndHeight,
                SubmitIcon = Application.Current?.FindResource(IconKeys.LogOut) as Geometry,
                SubmitText = LocalizationService.Instance[nameof(Messages.Leave)],
            }.ShowDialog<bool?>(dialogWindow)
        );

        return result is true;
    }

    private static StackPanel CreateMessageContent(object message)
    {
        Control messageControl =
            message as Control ?? new TextBlock { Text = message.ToString(), TextWrapping = TextWrapping.Wrap };

        return new StackPanel
        {
            Children =
            {
                new Grid { Children = { messageControl }, Classes = { "settings-row" } },
            },
            Width = 720,
        };
    }
}
