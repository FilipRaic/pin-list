using Avalonia.Headless.XUnit;
using Xunit;

namespace PinList.Tests;

/// <summary>
/// Getting to PinList on a Mac: never a Dock icon, PinList comes to the front when the PinList window is shown,
/// and opening PinList again (Finder, Launchpad, Spotlight) shows something. The macOS call is replaced by a counter.
/// </summary>
public class MacAccessTests : UiTest
{
    int _forward;
    readonly Action _before = App.BringAppForward;

    public MacAccessTests() => App.BringAppForward = () => _forward++;

    public override void Dispose()
    {
        base.Dispose();
        App.BringAppForward = _before;
    }

    [AvaloniaFact]
    public void Showing_the_PinList_window_brings_PinList_forward()
    {
        App.ShowListsWindow();
        Pump();
        Assert.Equal(1, _forward);

        App.ShowSettings(); // another section of the same window, also to the front
        Pump();
        Assert.Equal(2, _forward);
        App.MainWindow!.Close(); // the close button only hides it
        Pump();
        Assert.Equal(2, _forward);
    }

    [AvaloniaFact]
    public void Widgets_alone_never_bring_PinList_forward()
    {
        Open(MakeBoard(("A", new string[0])));
        Assert.Equal(0, _forward);
    }

    [AvaloniaFact]
    public void Reopen_with_the_window_hidden_brings_the_widgets_forward()
    {
        var w = Open(MakeBoard(("A", new string[0])));
        w.Hide();
        App.OnReopen();
        Pump();
        Assert.True(w.IsVisible);
        Assert.Null(App.MainWindow);
    }

    [AvaloniaFact]
    public void Reopen_with_no_widgets_opens_All_lists()
    {
        App.OnReopen();
        Pump();
        Assert.True(App.MainWindow!.IsVisible);
        Assert.Equal(MainSection.Lists, App.MainWindow.Section);
        Assert.Equal(1, _forward);
    }

    [AvaloniaFact]
    public void Reopen_while_the_window_is_open_keeps_its_section_and_brings_it_forward()
    {
        Open(MakeBoard(("A", new string[0]))); // widgets too: the window still wins
        App.ShowArchive();
        Pump();
        App.OnReopen();
        Pump();
        Assert.Equal(MainSection.Archive, App.MainWindow!.Section);
        Assert.True(App.MainWindow.IsActive);
        Assert.Equal(2, _forward);
    }

    [AvaloniaFact]
    public void Reopen_while_the_window_is_open_leaves_focus_and_announcements_alone()
    {
        App.ShowListsWindow(); // no lists: New list is focused and the empty text announced once
        Pump();
        A11y.LastAnnouncement = null;
        App.OnReopen();
        Pump();
        Assert.Null(A11y.LastAnnouncement);
        Assert.True(App.MainWindow!.IsActive);
    }
}
