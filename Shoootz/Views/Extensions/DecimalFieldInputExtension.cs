using System;
using System.Globalization;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Input;

namespace Shoootz.Views.Extensions;

internal static partial class DecimalFieldInputExtension
{
    public static void Filter(TextBox textBox, TextInputEventArgs e, double maximum)
    {
        if (string.IsNullOrEmpty(e.Text))
        {
            return;
        }

        string text = textBox.Text ?? string.Empty;
        int selectionStart = Math.Min(Math.Min(textBox.SelectionStart, textBox.SelectionEnd), text.Length);
        int selectionEnd = Math.Min(Math.Max(textBox.SelectionStart, textBox.SelectionEnd), text.Length);
        string result = text.Remove(selectionStart, selectionEnd - selectionStart).Insert(selectionStart, e.Text);

        if (!InputPattern().IsMatch(result) || Parse(result) > maximum)
        {
            e.Handled = true;
        }
    }

    public static string Format(double value)
    {
        return value.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',');
    }

    public static bool IsValid(string? text, double maximum)
    {
        return text is not null && ValuePattern().IsMatch(text) && Parse(text) <= maximum;
    }

    public static double Parse(string? text)
    {
        return double.TryParse(
            text?.Replace(',', '.'),
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out double value
        )
            ? value
            : 0;
    }

    [GeneratedRegex("^[0-9]*(,[0-9]?)?$")]
    private static partial Regex InputPattern();

    [GeneratedRegex("^[0-9]+(,[0-9]?)?$")]
    private static partial Regex ValuePattern();
}
