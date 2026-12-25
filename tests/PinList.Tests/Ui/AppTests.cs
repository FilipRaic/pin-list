using System.Reflection;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Threading;
using Microsoft.Win32;
using Xunit;

namespace PinList.Tests;

/// <summary>The app as a whole: start and stop, the tray icon, themes, system events, reminders, export and import.</summary>
public class AppTests : UiTest
{
    /// <summary>Waits (pumping) until an async action of the app has finished.</summary>
    static void Await(Task t)
    {
        Assert.True(UiHost.WaitUntil(() => t.IsCompleted));
        t.GetAwaiter().GetResult();
    }

    /// <summary>The system closes the window (like Windows does to the widgets when Explorer restarts).</summary>
    static void ClosedBySystem(Window w)
    {
        var impl = typeof(TopLevel).GetProperty("PlatformImpl", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)!.GetValue(w)!;
        ((Action?)impl.GetType().GetProperty("Closed")!.GetValue(impl))?.Invoke();
        Pump();
    }

    static Color Brush(string key) => ((ImmutableSolidColorBrush)App.Resources[key]!).Color;

    // ================= Start and stop =================

    [AvaloniaFact]
    public void ConfigureCore_routes_store_messages_to_dialogs()
    {
        var before = Store.Notify;
        try
        {
            Store.Notify = (_, _) => { };
            App.ConfigureCore();
            Assert.Equal((Action<string, bool>)App.ShowStoreMessage, Store.Notify);
            Assert.IsType<AvaloniaUiTimer>(UiTimers.Create());
            Assert.Equal("Use Windows setting", Themes.SystemThemeName);
        }
        finally { Store.Notify = before; }
    }

    [AvaloniaFact]
    public void Inter_is_the_default_font()
    {
        var text = new TextBlock { Text = "Hello" };
        var window = new Window { Content = text };
        window.Show();
        Pump();
        Assert.Contains("Inter", text.FontFamily.Name);
        window.Close();
    }

    [AvaloniaFact]
    public void Started_with_its_own_data_tray_and_autostart_entry()
    {
        Assert.StartsWith("PinList.", App.InstanceName); // its own single-instance name for the test folder
        Assert.Same(Tray, App.Tray);
        Assert.NotNull(App.ReminderService);
        Autostart.RunKey = UiHost.TestRunKey;
        Assert.True(Autostart.IsEnabled()); // first run turned it on (in the test key)
        Assert.True(File.Exists(Path.Combine(UiHost.DataDir, "data.json")));
    }

    [AvaloniaFact]
    public void Stop_saves_and_releases_and_Start_brings_everything_back()
    {
        App.Stop();
        Assert.True(App.ShuttingDown);
        Assert.True(Tray.Disposed);
        Assert.False(App.ReminderService.IsRunning);
        App.ShowReminders(new[] { new TodoItem { Text = "x" } }); // no tray any more: ignored
        Assert.Empty(Tray.Notifications);

        Tray.Disposed = false;
        Assert.True(App.Start()); // its data folder, with no lists since the first run
        Assert.False(App.ShuttingDown);
        Assert.Equal(UiHost.DataDir, Store.Dir);
        Assert.True(App.MainWindow!.IsVisible); // no widgets: the PinList window is the way in
        Assert.True(App.ReminderService.IsRunning);
        Store.UseDirectory(Dir); // back to this test's folder
    }

    [AvaloniaFact]
    public void A_second_start_signals_the_first_and_quits()
    {
        var w = OpenNew(("A", new string[0]));
        w.Hide();
        Assert.False(App.Start()); // already running: tells the running one, which shows its widgets
        Assert.True(UiHost.WaitUntil(() => w.IsVisible));
    }

    /// <summary>
    /// Avalonia throws when the app ends before its message loop runs, and a second copy finds that out while it
    /// starts. It crashed without a message every time (seen when a new version was started while the old one ran).
    /// </summary>
    [AvaloniaFact]
    public void A_second_copy_quits_only_once_the_message_loop_runs()
    {
        App.QuitSecondCopy();
        Assert.True(App.ShuttingDown);
        Assert.Equal(0, UiHost.ShutdownRequests); // still starting
        Pump();
        Assert.Equal(1, UiHost.ShutdownRequests);
        App.ShuttingDown = false;
    }

    [AvaloniaFact]
    public void A_start_deletes_the_installer_of_the_last_update()
    {
        App.Stop();
        Directory.CreateDirectory(UpdateInstaller.Folder);
        File.WriteAllText(Path.Combine(UpdateInstaller.Folder, "PinList-Setup-2.3.0.exe"), "x");
        Assert.True(App.Start());
        Assert.False(Directory.Exists(UpdateInstaller.Folder));
        Store.UseDirectory(Dir); // back to this test's folder
    }

    [AvaloniaFact]
    public void Exit_and_signing_out_save_first()
    {
        App.ExitApp();
        Assert.Equal(1, UiHost.ShutdownRequests);
        Assert.True(App.ShuttingDown);

        App.ShuttingDown = false;
        App.OnSessionEnding(null, EventArgs.Empty);
        Assert.True(App.ShuttingDown);
        App.ShuttingDown = false;
    }

    /// <summary>Windows shutting down or Cmd+Q on a Mac: PinList saves, and never says no.</summary>
    [AvaloniaFact]
    public void A_shutdown_request_saves_and_is_never_refused()
    {
        var w = OpenNew(("A", new[] { "x" }));
        w.Board.Categories[0].Items[0].Text = "changed before shutdown";
        Store.Saver = new PendingSaver(); // a save is waiting
        var e = new Avalonia.Controls.ApplicationLifetimes.ShutdownRequestedEventArgs();
        App.OnShutdownRequested(null, e);
        Assert.False(e.Cancel);
        Assert.True(App.ShuttingDown);
        Assert.Contains("changed before shutdown", File.ReadAllText(Path.Combine(Dir, "data.json"))); // saved right away
        App.ShuttingDown = false;
    }

    sealed class PendingSaver : ISaveScheduler
    {
        public void Schedule() { }
        public bool CancelPending() => true;
    }

    // ================= Errors =================

    sealed class ThrowingSaver : ISaveScheduler
    {
        public void Schedule() { }
        public bool CancelPending() => throw new IOException("disk gone");
    }

    [AvaloniaFact]
    public void Errors_are_logged()
    {
        // an error on the UI thread (the event args are made the way the dispatcher makes them)
        var uiError = (DispatcherUnhandledExceptionEventArgs)typeof(DispatcherUnhandledExceptionEventArgs)
            .GetConstructors(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance).Single()
            .Invoke(new object[] { Dispatcher.UIThread });
        var exception = typeof(DispatcherUnhandledExceptionEventArgs).GetProperty("Exception")!;
        if (exception.CanWrite) exception.SetValue(uiError, new InvalidOperationException("ui boom"));
        else typeof(DispatcherUnhandledExceptionEventArgs).GetFields(BindingFlags.NonPublic | BindingFlags.Instance)
            .First(f => f.FieldType == typeof(Exception)).SetValue(uiError, new InvalidOperationException("ui boom"));
        App.OnUiError(uiError);
        Assert.True(uiError.Handled); // logged, and the app keeps running

        App.OnFatalError("fatal boom");
        Store.Saver = new ThrowingSaver();
        App.OnFatalError("second boom"); // saving fails too: logged as well
        Store.Saver = Saver; // the next test's start saves through it

        var args = new UnobservedTaskExceptionEventArgs(new AggregateException(new Exception("task boom")));
        App.OnBackgroundError(args);
        Assert.True(args.Observed);

        var log = File.ReadAllText(Path.Combine(Dir, "log.txt"));
        Assert.Contains("ui boom", log);
        Assert.Contains("fatal boom", log);
        Assert.Contains("disk gone", log);
        Assert.Contains("task boom", log);
    }

    // ================= Theme and system settings =================

    [AvaloniaFact]
    public void Theme_choices_and_following_Windows()
    {
        Assert.Equal(new[] { "System", "Light", "Dark" }, Themes.AppThemes.Select(t => t.Key));
        Assert.Equal("Use Windows setting", Themes.AppThemes[0].Name);

        App.SetTheme("System");
        Themes.SystemDarkSource = () => false;
        App.OnUserPreferenceChanged(null, new UserPreferenceChangedEventArgs(UserPreferenceCategory.General));
        Pump();
        Assert.Equal(Color.Parse("#FFFFFF"), Brush("Raised"));
        Assert.Equal(Brush("Raised"), Brush("MenuFlyoutPresenterBackground")); // menus use the app's colors
        Assert.Equal(Avalonia.Styling.ThemeVariant.Light, App.RequestedThemeVariant);

        App.SetTheme("Dark");
        Assert.Equal(Color.Parse("#2C2C2F"), Brush("Raised"));
        Assert.True(Saver.Requests > 0); // the choice is saved
    }

    [AvaloniaFact]
    public void Contrast_theme_and_text_size_changes_reach_every_window()
    {
        var w = OpenNew(("A", new string[0]));
        App.ShowArchive();
        Pump();
        var contrast = new ContrastColors(Colors.Black, Colors.White, Colors.Cyan, Colors.Black, Colors.Yellow);
        Themes.ContrastSource = () => contrast;
        App.RefreshAllWindows();
        Assert.Equal(Colors.Black, ((ImmutableSolidColorBrush)w.Resources["BoardBg"]!).Color);
        Assert.Equal(Colors.Cyan, Brush("Accent"));
        Assert.Equal(Colors.Cyan, Brush("ItemHover"));

        A11y.TextScaleSource = () => 2.0;
        App.RefreshAllWindows();
        Assert.Equal(2.0, ((ScaleTransform)Named<LayoutTransformControl>(w, "Scaler").LayoutTransform!).ScaleX);
        Assert.Equal(2.0, ((ScaleTransform)Named<LayoutTransformControl>(App.MainWindow!, "Scaler").LayoutTransform!).ScaleX);
    }

    [AvaloniaFact]
    public void Monitor_changes_bring_lost_widgets_back()
    {
        var w = OpenNew(("A", new string[0]));
        w.Board.X = -100000; // its monitor was unplugged
        App.OnDisplaySettingsChanged(null, EventArgs.Empty);
        Pump();
        Assert.InRange(w.Left, Displays.Primary.Left - 1, Displays.Primary.Right);
    }

    [AvaloniaFact]
    public void Widgets_moved_by_Windows_go_back_once_the_monitors_settle()
    {
        var old = App.DisplaySettleDelay;
        App.DisplaySettleDelay = TimeSpan.FromMilliseconds(50);
        try
        {
            var w = OpenNew(("A", new string[0]));
            var (x, y, width) = (w.Left, w.Top, w.Width);
            App.OnDisplaySettingsChanged(null, EventArgs.Empty);
            Pump();
            Assert.True(BoardWindow.DisplayChanging);

            // Windows moves the widget once more after reporting the change (a monitor waking up)
            w.Left = x + 300;
            w.Width = width + 40;
            UiHost.Wait(TimeSpan.FromMilliseconds(300));
            Assert.Equal(x, w.Left, 0);
            Assert.Equal(width, w.Width);
            Assert.False(BoardWindow.DisplayChanging);

            // waking up from sleep does the same
            w.Top = y + 200;
            App.OnPowerModeChanged(null, new PowerModeChangedEventArgs(PowerModes.Resume));
            UiHost.Wait(TimeSpan.FromMilliseconds(300));
            Assert.Equal(y, w.Top, 0);

            // other power events don't move anything
            w.Top = y + 200;
            App.OnPowerModeChanged(null, new PowerModeChangedEventArgs(PowerModes.Suspend));
            UiHost.Wait(TimeSpan.FromMilliseconds(300));
            Assert.Equal(y + 200, w.Top, 0);

            // nor does anything while the app is exiting
            App.ShuttingDown = true;
            App.OnDisplaySettingsChanged(null, EventArgs.Empty);
            UiHost.Wait(TimeSpan.FromMilliseconds(150));
            Assert.Equal(y + 200, w.Top, 0);
            App.ShuttingDown = false;
        }
        finally { App.DisplaySettleDelay = old; }
    }

    // ================= Widgets closed by the system =================

    [AvaloniaFact]
    public void A_widget_closed_by_Windows_is_reopened()
    {
        App.ReopenDelay = TimeSpan.FromMilliseconds(50);
        try
        {
            var w = OpenNew(("A", new string[0]));
            ClosedBySystem(w); // like an Explorer restart
            Assert.DoesNotContain(w, App.OpenWindows);
            Assert.True(UiHost.WaitUntil(() => App.OpenWindows.Any(x => x.Board == w.Board)));

            // deleted meanwhile: not reopened
            var gone = OpenNew(("B", new string[0]));
            ClosedBySystem(gone);
            Store.Data.Boards.Remove(gone.Board);
            UiHost.Wait(TimeSpan.FromMilliseconds(150));
            Assert.DoesNotContain(App.OpenWindows, x => x.Board == gone.Board);

            // reopened meanwhile by something else: not twice
            var twice = OpenNew(("C", new string[0]));
            ClosedBySystem(twice);
            App.OpenBoard(twice.Board);
            UiHost.Wait(TimeSpan.FromMilliseconds(150));
            Assert.Single(App.OpenWindows, x => x.Board == twice.Board);
        }
        finally { App.ReopenDelay = TimeSpan.FromSeconds(2); }
    }

    [AvaloniaFact]
    public void A_widget_closed_by_Windows_while_the_app_exits_is_not_reopened()
    {
        App.ReopenDelay = TimeSpan.FromMilliseconds(50);
        try
        {
            var w = OpenNew(("A", new string[0]));
            ClosedBySystem(w);
            App.ShuttingDown = true; // the exit started before the reopen timer ran
            UiHost.Wait(TimeSpan.FromMilliseconds(150));
            Assert.DoesNotContain(App.OpenWindows, x => x.Board == w.Board);
            App.ShuttingDown = false;
        }
        finally { App.ReopenDelay = TimeSpan.FromSeconds(2); }
    }

    [AvaloniaFact]
    public void First_run_starts_with_no_lists_and_opens_All_lists()
    {
        App.Stop();
        File.Delete(Path.Combine(UiHost.DataDir, "data.json"));
        Tray.Disposed = false;
        Assert.True(App.Start());
        Assert.Empty(Store.Data.Boards);
        Assert.True(File.Exists(Path.Combine(UiHost.DataDir, "data.json"))); // saved right away
        Autostart.RunKey = UiHost.TestRunKey;
        Assert.True(Autostart.IsEnabled());
        Assert.Empty(App.OpenWindows);
        Assert.True(App.MainWindow!.IsVisible);
        Assert.Equal(MainSection.Lists, App.MainWindow.Section);
        Assert.True(App.MainWindow.Lists.HomeEmptyVisible);
        Store.UseDirectory(Dir);
    }

    [AvaloniaFact]
    public void A_start_where_no_list_is_on_this_desktop_opens_All_lists()
    {
        App.Stop();
        File.WriteAllText(Path.Combine(UiHost.DataDir, "data.json"),
            """{ "version": 1, "boards": [ { "title": "Hidden", "widget": false } ] }""");
        Tray.Disposed = false;
        Assert.True(App.Start());
        Assert.Single(Store.Data.Boards);
        Assert.Empty(App.OpenWindows);
        Assert.True(App.MainWindow!.IsVisible);
        Assert.False(App.MainWindow.Lists.HomeEmptyVisible);
        Store.UseDirectory(Dir);
    }

    [AvaloniaFact]
    public void A_development_copy_leaves_start_with_Windows_alone()
    {
        App.Stop();
        App.Stop(); // stopping twice is harmless
        File.Delete(Path.Combine(UiHost.DataDir, "data.json"));
        App.ManageAutostart = false;
        try
        {
            Autostart.Set(false);
            Tray.Disposed = false;
            Assert.True(App.Start()); // a first run, but not in "Start with Windows"
            Assert.False(Autostart.IsEnabled());
        }
        finally { App.ManageAutostart = true; Autostart.Set(true); }
        Store.UseDirectory(Dir);
    }

    [AvaloniaFact]
    public void A_data_file_without_lists_starts_empty()
    {
        App.Stop();
        File.WriteAllText(Path.Combine(UiHost.DataDir, "data.json"), """{ "version": 1, "boards": [] }""");
        Tray.Disposed = false;
        Assert.True(App.Start());
        Assert.Empty(Store.Data.Boards);
        Assert.True(App.MainWindow!.IsVisible);
        Store.UseDirectory(Dir);
    }

    // ================= Tray icon =================

    [AvaloniaFact]
    public async Task A_tray_icon_that_cannot_be_created_does_not_stop_PinList()
    {
        App.Stop();
        var realTray = App.CreateTrayIcon;
        App.CreateTrayIcon = () => throw new InvalidOperationException("no status bar");
        try
        {
            Tray.Disposed = false;
            Assert.True(App.Start()); // starts anyway, the PinList window is the way in
            Assert.Null(App.Tray);
            Assert.True(App.MainWindow!.IsVisible);
            Assert.Contains("Tray icon: no status bar", File.ReadAllText(Path.Combine(UiHost.DataDir, "log.txt")));

            // things that would use the tray don't fail without one
            var updates = new Updates(_ => Task.FromResult<UpdateInfo?>(new UpdateInfo(new Version(9, 0, 0))), new Version(2, 0, 0));
            App.UseUpdates(updates);
            updates.Enabled = true;
            await updates.CheckNow();
            App.ShowReminders(new[] { new TodoItem { Text = "x" } });
        }
        finally
        {
            App.CreateTrayIcon = realTray;
            App.Stop();
            Tray.Disposed = false;
            App.Start();
            Store.UseDirectory(Dir);
        }
    }

    [AvaloniaFact]
    public void Tray_left_click_shows_the_widgets_with_focus_in_the_last()
    {
        var w1 = OpenNew(("A", new string[0]));
        var w2 = OpenNew(("B", new string[0]));
        w1.Hide();
        Tray.ClickLeft();
        Pump();
        Assert.True(w1.IsVisible);
        Assert.True(w2.IsKeyboardFocusWithin);

        Tray.ClickLeft(); // focus already in it: stays where it is
        foreach (var w in App.OpenWindows.ToList()) w.CloseForReload();
        Tray.ClickLeft(); // no widgets: nothing to do
    }

    [AvaloniaFact]
    public void Tray_menu()
    {
        var w = OpenNew(("A", new string[0]));
        w.Board.Style = "Green";
        Tray.ClickRight();
        var menu = App.LastTrayMenu!;
        Assert.Equal(new object[] { "All lists", "New list", "Archive", "Show all widgets", "Settings", "Exit" },
            menu.Items.OfType<MenuItem>().Select(m => m.Header!));
        Assert.All(menu.Items.OfType<MenuItem>(), m => Assert.NotNull(m.Icon)); // every entry has an icon
        Assert.DoesNotContain(menu.Items.OfType<MenuItem>(), m => m.Items.Count > 0); // no submenus

        ChooseFromMenu(menu, "New list");
        Assert.Equal("Green", Store.Data.Boards.Last().Style); // like the last widget

        ChooseFromMenu(App.ShowTrayMenu(), "Archive");
        Assert.Equal(MainSection.Archive, App.MainWindow!.Section);
        ChooseFromMenu(App.ShowTrayMenu(), "Show all widgets");
        ChooseFromMenu(App.ShowTrayMenu(), "Settings");
        Assert.Equal(MainSection.Settings, App.MainWindow!.Section);
        ChooseFromMenu(App.ShowTrayMenu(), "Exit");
        Assert.Equal(1, UiHost.ShutdownRequests);
        App.ShuttingDown = false;
    }

    [AvaloniaFact]
    public void The_tray_menu_shows_above_the_hidden_icons_popup()
    {
        // The taskbar's hidden icons popup (^) is a topmost window. The menu's popup is owned by the host window
        // and is only topmost when the host is, so with a normal host the menu opened behind that popup.
        App.ShowTrayMenu();
        var host = App.TrayMenuHost!;
        Assert.True(host.Topmost);
        Assert.False(host.ShowInTaskbar);
    }

    [AvaloniaFact]
    public void The_menu_bar_menu_has_the_same_commands()
    {
        // macOS shows these entries in its menu bar menu (Windows shows the menu above on right click)
        var entries = Tray.Menu;
        Assert.Equal(new[] { "All lists", "New list", "Archive", "Show all widgets", "-", "Settings", "Exit" },
            entries.Select(e => e.Text));
        OpenNew(("A", new string[0]));
        entries.Single(e => e.Text == "New list").Action!();
        Assert.Equal(2, App.OpenWindows.Count);
        entries.Single(e => e.Text == "Archive").Action!();
        Assert.Equal(MainSection.Archive, App.MainWindow!.Section);
        entries.Single(e => e.Text == "Show all widgets").Action!();
        entries.Single(e => e.Text == "Settings").Action!();
        Assert.Equal(MainSection.Settings, App.MainWindow!.Section);
        entries.Single(e => e.Text == "Exit").Action!();
        Assert.Equal(1, UiHost.ShutdownRequests);
        App.ShuttingDown = false;
    }

    [AvaloniaFact]
    public void New_list_from_the_tray_with_no_widgets_open_uses_the_default_look()
    {
        Assert.Empty(App.OpenWindows);
        ChooseFromMenu(App.ShowTrayMenu(), "New list");
        var b = Store.Data.Boards.Last();
        Assert.Equal(("Dark", true), (b.Style, b.Transparent));
        Assert.Single(App.OpenWindows, x => x.Board == b);
    }

    [AvaloniaFact]
    public void Tray_icon_image_falls_back_when_the_app_icon_is_missing()
    {
        using var icon = App.LoadTrayIcon();
        Assert.True(icon.Width > 0);
        var real = App.TrayIconUri;
        App.TrayIconUri = "avares://PinList/Assets/missing.ico";
        try { Assert.Equal(System.Drawing.SystemIcons.Application.Size, App.LoadTrayIcon().Size); } // the standard Windows icon
        finally { App.TrayIconUri = real; }
    }

    // ================= Reminders =================

    [AvaloniaFact]
    public void Due_reminders_show_a_notification_and_clicking_it_shows_the_item()
    {
        var w = OpenNew(("A", new[] { "a", "Call the bank" }));
        var item = w.Board.Categories[0].Items[1];
        item.ReminderAt = new DateTime(2030, 1, 1, 9, 0, 0);
        App.ReminderService.Clock = () => new DateTime(2030, 1, 1, 9, 0, 5);
        App.ReminderService.Check();
        Assert.Equal(("Reminder", "Call the bank"), Tray.Notifications.Single());

        Tray.ClickNotification();
        Pump();
        Assert.True(item.IsActive);
        Assert.Same(Row(w, item), Focused(w));

        Actions.Delete(item);
        Tray.ClickNotification(); // the item is gone meanwhile: just shows the widgets
    }

    // ================= Export and import =================

    static string WriteFile(string dir, string name, string json)
    {
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, name);
        File.WriteAllText(path, json);
        return path;
    }

    const string ImportJson = """
        { "version": 1, "boards": [ { "id": "b", "title": "Imported", "categories": [ { "id": "c", "name": "General", "items": [ { "text": "from file" } ] } ] } ],
          "archive": [ { "text": "done", "categoryId": "c", "completedAt": "2026-01-01T00:00:00" } ] }
        """;

    [AvaloniaFact]
    public void Export_writes_the_file_or_says_why_not()
    {
        MakeBoard(("A", new[] { "a" }));
        Await(App.ExportData(null)); // cancelled
        Assert.False(Directory.Exists(Path.Combine(Dir, "out")));

        Dialogs.SaveFileAnswer = Path.Combine(Dir, "export.json");
        Directory.CreateDirectory(Dir);
        Await(App.ExportData(null));
        Assert.Contains("\"a\"", File.ReadAllText(Dialogs.SaveFileAnswer));

        Dialogs.SaveFileAnswer = Path.Combine(Dir, "missing folder", "export.json");
        Await(App.ExportData(null));
        Assert.Contains(Dialogs.Shown, s => s.StartsWith("Export failed: "));
    }

    [AvaloniaFact]
    public void Import_cancelled_or_unreadable()
    {
        Await(App.ImportData(null)); // no file chosen
        Assert.Equal(new[] { "open" }, Dialogs.Shown);

        Dialogs.OpenFileAnswer = WriteFile(Dir, "bad.json", "not json");
        Await(App.ImportData(null));
        Assert.Contains(Dialogs.Shown, s => s.StartsWith("This file can't be imported: "));

        Dialogs.OpenFileAnswer = WriteFile(Dir, "good.json", ImportJson);
        Await(App.ImportData(null)); // the question is answered with Esc
        Assert.Contains(Dialogs.Shown, s => s.StartsWith("Import good.json?: 1 list with 1 item, and 1 completed item in the archive."));
        Assert.Empty(Store.Data.Boards);
    }

    [AvaloniaFact]
    public void Import_adds_widgets_next_to_the_existing_ones()
    {
        var mine = OpenNew(("Mine", new[] { "mine" }));
        Dialogs.OpenFileAnswer = WriteFile(Dir, "good.json", ImportJson);
        Dialogs.ChooseAnswer = _ => 2; // Add
        Await(App.ImportData(mine));
        Assert.Equal(new[] { "Test", "Imported" }, Store.Data.Boards.Select(b => b.Title));
        Assert.Contains(App.OpenWindows, w => w.Board.Title == "Imported");
        Assert.Single(Store.Data.Archive);
    }

    [AvaloniaFact]
    public void Import_can_replace_everything()
    {
        var mine = OpenNew(("Mine", new[] { "mine" }));
        App.ShowArchive();
        Actions.SetItemText(mine.Board.Categories[0].Items[0], "changed");
        Dialogs.OpenFileAnswer = WriteFile(Dir, "newer.json", ImportJson.Replace("\"version\": 1", "\"version\": 99"));
        Dialogs.ChooseAnswer = _ => 1; // Replace everything
        Await(App.ImportData(null));
        Pump();
        Assert.Contains(Dialogs.Shown, s => s.Contains("from a newer version of PinList"));
        Assert.Equal(new[] { "Imported" }, Store.Data.Boards.Select(b => b.Title));
        Assert.False(mine.IsVisible);
        Assert.Equal(new[] { "done" }, App.MainWindow!.Archive.Shown.Select(a => a.Text)); // the open archive shows the imported one
        Assert.Single(App.OpenWindows);
        Assert.False(Actions.CanUndo); // the old undo history doesn't fit the new data
        Assert.Single(Directory.GetFiles(Path.Combine(Dir, "backups"), "before-import-*.json"));
    }

    [AvaloniaFact]
    public void Replacing_says_that_synced_windows_stay()
    {
        var mine = OpenNew(("Mine", new[] { "mine" }));
        mine.Board.Synced = true;
        Dialogs.OpenFileAnswer = WriteFile(Dir, "good.json", ImportJson);
        Dialogs.ChooseAnswer = _ => 1; // Replace everything
        Await(App.ImportData(null));
        Pump();
        Assert.Contains(Dialogs.Shown, s => s.Contains("Synced lists aren't replaced."));
        Assert.Equal(new[] { "Test", "Imported" }, Store.Data.Boards.Select(b => b.Title));
    }

    [AvaloniaFact]
    public void Replacing_everything_with_an_empty_file_leaves_no_lists_and_opens_All_lists()
    {
        OpenNew(("A", new string[0]));
        Dialogs.OpenFileAnswer = WriteFile(Dir, "empty.json", """{ "version": 1, "boards": [] }""");
        Dialogs.ChooseAnswer = _ => 1;
        Await(App.ImportData(null));
        Pump();
        Assert.Empty(Store.Data.Boards);
        Assert.Empty(App.OpenWindows);
        Assert.True(App.MainWindow!.IsVisible);
        Assert.True(App.MainWindow.Lists.HomeEmptyVisible);
    }

    [AvaloniaFact]
    public void Importing_with_Add_into_no_lists_opens_the_widgets_and_hides_the_empty_text()
    {
        App.ShowListsWindow();
        Pump();
        Assert.True(App.MainWindow!.Lists.HomeEmptyVisible);
        Dialogs.OpenFileAnswer = WriteFile(Dir, "good.json", ImportJson);
        Dialogs.ChooseAnswer = _ => 2; // Add
        Await(App.ImportData(null));
        Pump();
        Assert.Single(App.OpenWindows);
        Assert.False(App.MainWindow.Lists.HomeEmptyVisible);
    }

    [AvaloniaFact]
    public void A_failing_import_says_so()
    {
        Dialogs.OpenFileAnswer = WriteFile(Dir, "good.json", ImportJson);
        File.WriteAllText(Path.Combine(Dir, "backups"), "a file where the backups folder should be");
        Dialogs.ChooseAnswer = _ => 1;
        Await(App.ImportData(null));
        Assert.Contains(Dialogs.Shown, s => s.StartsWith("Import failed: "));
    }

    [AvaloniaFact]
    public void Store_messages_use_the_app_dialog()
    {
        App.ShowStoreMessage("Backup loaded", false);
        App.ShowStoreMessage("Damaged", true);
        Assert.Equal(new[] { "PinList: Backup loaded", "PinList couldn't load your lists: Damaged" }, Dialogs.Shown);
    }

    [AvaloniaFact]
    public void Dialogs_without_a_widget_belong_to_a_hidden_helper_window()
    {
        Assert.Empty(App.OpenWindows);
        var host = App.AnyWindow();
        Assert.Same(host, App.AnyWindow()); // created once
        var w = OpenNew(("A", new string[0]));
        Assert.Same(w, App.AnyWindow()); // a widget is better
        App.ShowArchive();
        w.Hide();
        Assert.Same(App.MainWindow, App.AnyWindow());
    }
}
