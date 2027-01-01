using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;

namespace PinList;

/// <summary>The licenses of everything inside PinList, in the desktop's dialog and the phone's sheet.</summary>
public static class LicensesView
{
    /// <summary>
    /// A box of <paramref name="height"/> that scrolls through the licenses. They have thousands of paragraphs, so only
    /// the ones on the screen exist.
    /// </summary>
    public static ScrollViewer Build(double fontSize, double height) => new()
    {
        Height = height,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        Content = new ItemsControl
        {
            ItemsSource = Legal.Licenses(),
            ItemsPanel = new FuncTemplate<Panel?>(() => new VirtualizingStackPanel()),
            ItemTemplate = new FuncDataTemplate<string>((text, _) => Paragraph(text, fontSize)),
        },
    };

    /// <summary>A paragraph, or the name of the next part of the licenses with a line about it under it.</summary>
    static Control Paragraph(string? text, double fontSize)
    {
        var lines = (text ?? "").Split('\n');
        if (lines.Length != 4 || !lines[0].StartsWith("====")) return Line(text ?? "", fontSize, new Thickness(0, 0, 0, 10));

        var name = Line(lines[1], fontSize + 2, new Thickness(0, 14, 0, 2));
        name.Classes.Add("licensename");
        return new StackPanel { Children = { name, Line(lines[2], fontSize, new Thickness(0, 0, 0, 10)) } };
    }

    static TextBlock Line(string text, double fontSize, Thickness margin)
    {
        var block = new TextBlock { Text = text, FontSize = fontSize, LineHeight = fontSize * 1.4, Margin = margin };
        block.Classes.Add("license");
        return block;
    }
}
