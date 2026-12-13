using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Controls.ContentDialog;
using Shoootz.Common.Constants;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Dialog;
using Shoootz.Common.Services.Localization;

namespace Shoootz.Common.Views.Info;

/// <inheritdoc/>
public partial class AboutView : UserControl
{
    public AboutView()
    {
        InitializeComponent();
    }

    [GeneratedRegex(@"(?<!\n)\r?\n(?!\r?\n)")]
    private static partial Regex SingleLineBreakPattern();

    private void OnLicenseContentRequested(object? sender, string content)
    {
        _ = OpenLicenseDialogAsync(content);
    }

    private async Task OpenLicenseDialogAsync(string content)
    {
        TextBlock licenseText = new()
        {
            Text = SingleLineBreakPattern().Replace(content, " "),
            TextWrapping = TextWrapping.Wrap,
        };

        await DialogService.ShowAsync(this, window =>
            new ContentDialog
            {
                DialogContent = licenseText,
                DialogTitle = LocalizationService.Instance[nameof(Messages.MitLicense)],
                SizeToContent = SizeToContent.Height,
                SubmitText = LocalizationService.Instance[nameof(Messages.Close)],
                Width = DialogSizes.Width,
            }.ShowDialog(window)
        );
    }
}
