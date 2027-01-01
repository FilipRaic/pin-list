using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Xunit;

namespace PinList.Tests;

/// <summary>Shows a real dialog and lets the test answer it while it's open.</summary>
public abstract class DialogTest : UiTest
{
    /// <summary>Starts the dialog, runs <paramref name="act"/> on it once it's open, and returns its result.</summary>
    protected static T Run<T, TDialog>(Func<Task<T>> show, Action<TDialog> act) where TDialog : Window
    {
        var task = show();
        Pump();
        var dlg = Assert.IsType<TDialog>(DialogHost.Current);
        Assert.True(dlg.IsVisible);
        act(dlg);
        Pump();
        Assert.True(task.IsCompleted, "the dialog is still open");
        Assert.Null(DialogHost.Current);
        return task.Result;
    }
}

public class ConfirmDialogTests : DialogTest
{
    [AvaloniaFact]
    public void Dialogs_use_the_new_surfaces()
    {
        Run<int, ConfirmDialog>(() => ConfirmDialog.Choose(null, "Title", "Message", 0, ("OK", DialogButtonKind.Accent)), dlg =>
        {
            var surface = Named<Border>(dlg, "Surface");
            Assert.Equal(((Avalonia.Media.ISolidColorBrush)App.Resources["Raised"]!).Color, ((Avalonia.Media.ISolidColorBrush)surface.Background!).Color);
            Assert.Equal((Avalonia.CornerRadius)App.FindResource("R.Menu")!, surface.CornerRadius);
            Assert.Equal((double)App.FindResource("T.Body")!, dlg.FontSize);
            Click(Buttons(dlg)[0]);
        });
    }

    static List<Button> Buttons(ConfirmDialog d) => d.ButtonPanel.Children.OfType<Button>().ToList();

    [AvaloniaFact]
    public void Clicking_a_button_returns_its_index()
    {
        int result = Run<int, ConfirmDialog>(
            () => ConfirmDialog.Choose(null, "Delete \"Work\"?", "Items are gone for good.", 2,
                ("Cancel", DialogButtonKind.Normal), ("Keep", DialogButtonKind.Accent), ("Delete", DialogButtonKind.Danger)),
            d =>
            {
                Assert.Equal("Delete \"Work\"?", d.Title); // screen readers announce the title
                Assert.Equal("Items are gone for good.", AutomationProperties.GetHelpText(d));
                var b = Buttons(d);
                Assert.Equal(new object[] { "Cancel", "Keep", "Delete" }, b.Select(x => x.Content!));
                Assert.True(b[2].IsDefault);
                Assert.Contains("danger", b[2].Classes);
                Assert.Contains("accent", b[1].Classes);
                Assert.True(b[2].IsFocused); // focus starts on the default button
                Click(b[1]);
            });
        Assert.Equal(1, result);
    }

    [AvaloniaFact]
    public void Esc_returns_minus_one()
    {
        int result = Run<int, ConfirmDialog>(
            () => ConfirmDialog.Choose(null, "Title", "", 0, ("OK", DialogButtonKind.Accent)),
            d => Press(d, Key.Escape));
        Assert.Equal(-1, result);
    }

    [AvaloniaFact]
    public void A_new_version_shows_what_s_new_and_Get_it_returns_true()
    {
        var update = new UpdateInfo(new Version(2, 7, 0), Notes: "### Added\n- **New** thing");
        bool result = Run<bool, ConfirmDialog>(() => new AppDialogs().ShowUpdate(null, update), d =>
        {
            Assert.Equal("PinList 2.7.0 is out", d.Title);
            Assert.Equal("What's new:", Named<TextBlock>(d, "MessageText").Text);
            Assert.Equal(460, d.Width);
            var notes = Assert.IsType<ScrollViewer>(d.ExtraContent);
            Assert.Contains("releasenotes", Assert.IsType<StackPanel>(notes.Content).Classes);
            var b = Buttons(d);
            Assert.Equal(new object[] { "Later", "Get it" }, b.Select(x => x.Content!));
            Assert.True(b[1].IsDefault);
            Click(b[1]);
        });
        Assert.True(result);
    }

    [AvaloniaFact]
    public void A_dialog_without_an_owner_comes_to_the_front_but_does_not_stay_on_top()
    {
        var update = new UpdateInfo(new Version(2, 7, 0));
        Run<bool, ConfirmDialog>(() => ConfirmDialog.ShowUpdate(null, update), d =>
        {
            Assert.False(d.Topmost); // other apps can go over it, like over any other window
            Click(Buttons(d)[0]);
        });
    }

    [AvaloniaFact]
    public void A_dialog_over_its_owner_stays_on_top()
    {
        var owner = OpenNew(("A", new string[0]));
        Run<int, ConfirmDialog>(() => ConfirmDialog.Choose(owner, "Sure?", "", 0, ("OK", DialogButtonKind.Accent)), d =>
        {
            Assert.True(d.Topmost);
            Click(Buttons(d)[0]);
        });
    }

    [AvaloniaFact]
    public void A_new_version_without_notes_and_Later_returns_false()
    {
        var update = new UpdateInfo(new Version(2, 7, 0));
        bool later = Run<bool, ConfirmDialog>(() => ConfirmDialog.ShowUpdate(null, update), d =>
        {
            Assert.Equal("Get it downloads the new version.", Named<TextBlock>(d, "MessageText").Text);
            Assert.Null(d.ExtraContent);
            Assert.False(Named<ContentControl>(d, "Extra").IsVisible);
            Click(Buttons(d)[0]);
        });
        Assert.False(later);
        Assert.False(Run<bool, ConfirmDialog>(() => ConfirmDialog.ShowUpdate(null, update), d => Press(d, Key.Escape)));
    }

    [AvaloniaFact]
    public void A_download_shows_its_progress_and_closes_when_it_s_done()
    {
        IProgress<double>? progress = null;
        var done = new TaskCompletionSource<string>();
        var waiting = new AppDialogs().WaitForDownload(null, new Version(2, 13, 0), true, (p, _) =>
        {
            progress = p;
            return done.Task;
        });
        Pump();
        var dlg = Assert.IsType<ConfirmDialog>(DialogHost.Current);
        Assert.Equal("Downloading PinList 2.13.0", dlg.Title);
        Assert.Equal("When it's done, PinList closes and starts again with the new version.", Named<TextBlock>(dlg, "MessageText").Text);
        Assert.Equal(new object[] { "Cancel" }, Buttons(dlg).Select(b => b.Content!));
        var bar = Assert.IsType<ProgressBar>(dlg.ExtraContent);
        Assert.Equal("Download progress", Avalonia.Automation.AutomationProperties.GetName(bar));
        Assert.True(bar.IsIndeterminate); // nothing arrived yet
        Assert.Equal(App.FindResource("Accent"), bar.Foreground); // PinList's color, not Avalonia's

        progress!.Report(0.4);
        Assert.True(UiHost.WaitUntil(() => bar.Value == 0.4));
        Assert.False(bar.IsIndeterminate);
        Assert.Equal(1, bar.Maximum);

        done.SetResult("setup.exe");
        Assert.True(UiHost.WaitUntil(() => waiting.IsCompleted));
        Assert.Equal("setup.exe", waiting.Result);
        Pump();
        Assert.Null(DialogHost.Current);
    }

    [AvaloniaFact]
    public void Cancel_stops_the_download()
    {
        var waiting = new AppDialogs().WaitForDownload(null, new Version(2, 13, 0), false, async (_, ct) =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            return "never";
        });
        Pump();
        var dlg = Assert.IsType<ConfirmDialog>(DialogHost.Current);
        Assert.Equal("When it's done, Setup opens and installs it.", Named<TextBlock>(dlg, "MessageText").Text);
        Click(Buttons(dlg)[0]);
        Assert.True(UiHost.WaitUntil(() => waiting.IsCompleted));
        Assert.Null(waiting.Result);
    }

    [AvaloniaFact]
    public void Cancel_counts_even_when_the_download_finishes_at_that_moment()
    {
        var done = new TaskCompletionSource<string>();
        var waiting = new AppDialogs().WaitForDownload(null, new Version(2, 13, 0), false, (_, _) => done.Task);
        Pump();
        Press(DialogHost.Current!, Key.Escape);
        done.SetResult("setup.exe");
        Assert.True(UiHost.WaitUntil(() => waiting.IsCompleted));
        Assert.Null(waiting.Result);
    }

    [AvaloniaFact]
    public void A_failed_download_closes_the_window_and_throws()
    {
        var waiting = new AppDialogs().WaitForDownload(null, new Version(2, 13, 0), false,
            (_, _) => Task.FromException<string>(new HttpRequestException("offline")));
        Assert.True(UiHost.WaitUntil(() => waiting.IsCompleted));
        Assert.IsType<HttpRequestException>(waiting.Exception!.InnerException);
        Pump();
        Assert.Null(DialogHost.Current);
    }

    [AvaloniaFact]
    public void Release_notes_show_the_notes_with_one_Close_button()
    {
        Run<bool, ConfirmDialog>(async () =>
        {
            await new AppDialogs().ShowReleaseNotes(null, new Version(2, 10, 0, 0), "### Added\n- **New** thing");
            return true;
        }, d =>
        {
            Assert.Equal("What's new in 2.10.0", d.Title);
            Assert.False(Named<TextBlock>(d, "MessageText").IsVisible); // the notes say it all
            var notes = Assert.IsType<ScrollViewer>(d.ExtraContent);
            Assert.Contains("releasenotes", Assert.IsType<StackPanel>(notes.Content).Classes);
            var b = Assert.Single(Buttons(d));
            Assert.Equal("Close", b.Content);
            Assert.True(b.IsDefault);
            Assert.Contains("accent", b.Classes);
            Click(b);
        });
    }

    [AvaloniaFact]
    public void Licenses_scroll_to_the_last_one_and_close()
    {
        Run<bool, ConfirmDialog>(async () =>
        {
            await new AppDialogs().ShowLicenses(null);
            return true;
        }, d =>
        {
            Assert.Equal("Licenses", d.Title);
            var box = Assert.IsType<ScrollViewer>(d.ExtraContent);
            string[] Names() => FindAll<TextBlock>(box).Where(t => t.Classes.Contains("licensename")).Select(t => t.Text!).ToArray();
            Assert.Contains("Avalonia", Names());
            Assert.Contains(FindAll<TextBlock>(box), t => t.Text == "The user interface. https://avaloniaui.net");
            Assert.DoesNotContain(FindAll<TextBlock>(box), t => t.Text!.Contains("====")); // the file's lines are headings here

            for (int i = 0; i < 20; i++) { box.ScrollToEnd(); Pump(); } // the height is an estimate until the end is drawn
            Assert.DoesNotContain("Avalonia", Names());
            Assert.Contains(FindAll<TextBlock>(box), t => t.Text == Legal.Licenses()[^1]);
            var b = Assert.Single(Buttons(d));
            Assert.Equal("Close", b.Content);
            Click(b);
        });
    }

    [AvaloniaFact]
    public void Release_notes_of_a_version_without_them_say_so()
    {
        Run<bool, ConfirmDialog>(async () =>
        {
            await ConfirmDialog.ShowReleaseNotes(null, new Version(0, 0, 1), null);
            return true;
        }, d =>
        {
            Assert.Equal("This version has no release notes.", Named<TextBlock>(d, "MessageText").Text);
            Assert.Null(d.ExtraContent);
            Press(d, Key.Escape);
        });
    }

    [AvaloniaFact]
    public void Opens_over_its_owner_and_hides_an_empty_message()
    {
        var owner = OpenNew(("A", new string[0]));
        int result = Run<int, ConfirmDialog>(
            () => new AppDialogs().Choose(owner, "Sure?", "", 1, ("Cancel", DialogButtonKind.Normal), ("Delete", DialogButtonKind.Danger)),
            d =>
            {
                Assert.Same(owner, d.Owner);
                Assert.False(Named<TextBlock>(d, "MessageText").IsVisible);
                MouseDown(d); // dragging needs the real mouse; a simulated press must not break anything
                Click(Buttons(d)[0]);
            });
        Assert.Equal(0, result);
    }

    [AvaloniaFact]
    public void Text_size_makes_the_dialog_wider()
    {
        A11y.TextScaleSource = () => 1.5;
        A11y.RefreshTextScale();
        Run<int, ConfirmDialog>(
            () => ConfirmDialog.Choose(null, "T", "M", 0, ("OK", DialogButtonKind.Accent)),
            d =>
            {
                Assert.Equal(380 * 1.5, d.Width);
                Assert.IsType<ScaleTransform>(Named<LayoutTransformControl>(d, "Scaler").LayoutTransform);
                Press(d, Key.Escape);
            });
    }

    [AvaloniaFact]
    public void Keys_other_than_Esc_leave_the_dialog_open()
    {
        int result = Run<int, ConfirmDialog>(
            () => ConfirmDialog.Choose(null, "Title", "", 0, ("OK", DialogButtonKind.Accent)),
            d =>
            {
                Press(d, Key.A);
                Assert.True(d.IsVisible);
                Press(d, Key.Escape);
            });
        Assert.Equal(-1, result);
    }
}

public class DialogsHelperTests : UiTest
{
    [AvaloniaFact]
    public void Ask_is_true_only_for_the_second_button()
    {
        Dialogs.ChooseAnswer = _ => 1;
        Assert.True(PinList.Dialogs.Ask(null, "T", "M", "Delete").Result);
        Dialogs.ChooseAnswer = _ => 0;
        Assert.False(PinList.Dialogs.Ask(null, "T", "M", "Delete").Result);
        PinList.Dialogs.Info(null, "Info", "Text").Wait();
        Assert.Equal(new[] { "T: M", "T: M", "Info: Text" }, Dialogs.Shown);
    }

    [AvaloniaFact]
    public void File_pickers_without_a_choice_return_null()
    {
        var w = OpenNew(("A", new string[0]));
        var dialogs = new AppDialogs();
        var save = dialogs.SaveFile(w, "Export", "x.json");
        var open = dialogs.OpenFile(null, "Import"); // without an owner any PinList window is used
        UiHost.WaitUntil(() => save.IsCompleted && open.IsCompleted);
        Assert.Null(save.Result); // the headless platform has no file system dialogs
        Assert.Null(open.Result);
    }
}

public class DateDialogTests : DialogTest
{
    static readonly DateTime Morning = new(2030, 6, 12, 10, 15, 30); // a Wednesday

    public DateDialogTests() => DateDialog.Clock = () => Morning;

    static List<Button> Quick(DateDialog d) => d.Quick.Children.OfType<Button>().ToList();
    static void Cancel(DateDialog d) => Click(FindAll<Button>(d).First(b => b.IsCancel));

    DateTime? PickDue(DateTime? current, Action<DateDialog> act)
    {
        var owner = OpenNew(("A", new string[0]));
        return Run(() => new AppDialogs().PickDueDate(owner, current), act);
    }

    DateTime? PickReminder(DateTime? current, DateTime? due, Action<DateDialog> act)
    {
        var owner = OpenNew(("A", new string[0]));
        return Run(() => new AppDialogs().PickReminder(owner, current, due), act);
    }

    [AvaloniaFact]
    public void Only_Esc_closes_the_date_dialog()
    {
        var result = PickDue(null, d =>
        {
            Press(d, Key.A);
            Assert.True(d.IsVisible);
            Press(d, Key.Escape);
        });
        Assert.Null(result);
    }

    [AvaloniaTheory]
    [InlineData(0, "2030-06-12")] // Today
    [InlineData(1, "2030-06-13")] // Tomorrow
    [InlineData(2, "2030-06-17")] // Next week = next Monday
    public void Due_date_quick_choices(int button, string expected)
    {
        var result = PickDue(null, d =>
        {
            Assert.Equal("Add due date", d.Title);
            Assert.Equal(new object[] { "Today", "Tomorrow", "Next week" }, Quick(d).Select(b => b.Content!));
            Assert.False(Named<Grid>(d, "TimeRow").IsVisible);
            Assert.True(d.Calendar.IsKeyboardFocusWithin || d.Calendar.IsFocused);
            Click(Quick(d)[button]);
        });
        Assert.Equal(DateTime.Parse(expected), result);
    }

    [AvaloniaFact]
    public void Next_week_on_a_Monday_is_the_Monday_after()
    {
        DateDialog.Clock = () => new DateTime(2030, 6, 17, 9, 0, 0);
        var result = PickDue(null, d => Click(Quick(d)[2]));
        Assert.Equal(new DateTime(2030, 6, 24), result);
    }

    [AvaloniaFact]
    public void Picking_a_day_in_the_calendar_and_saving()
    {
        var result = PickDue(new DateTime(2030, 7, 1), d =>
        {
            Assert.Equal("Change due date", d.Title);
            Assert.Equal(new DateTime(2030, 7, 1), d.Calendar.SelectedDate);
            d.Calendar.SelectedDate = new DateTime(2030, 7, 4);
            MouseDown(d.Calendar); // pressing in the calendar doesn't drag the dialog
            MouseDown(Named<TextBlock>(d, "TitleText")); // pressing elsewhere drags it (needs the real mouse)
            Click(Named<Button>(d, "SaveButton"));
        });
        Assert.Equal(new DateTime(2030, 7, 4), result);
    }

    [AvaloniaFact]
    public void An_overdue_date_starts_on_today_and_past_days_are_blocked()
    {
        var result = PickDue(new DateTime(2030, 6, 1), d =>
        {
            Assert.Equal(Morning.Date, d.Calendar.SelectedDate);
            Assert.True(d.Calendar.BlackoutDates.Contains(Morning.Date.AddDays(-1)));
            Assert.False(d.Calendar.BlackoutDates.Contains(Morning.Date));
            Cancel(d);
        });
        Assert.Null(result);
    }

    [AvaloniaFact]
    public void Saving_without_a_day_shows_an_error()
    {
        var result = PickDue(null, d =>
        {
            d.Calendar.SelectedDate = null;
            d.ClickSave();
            Assert.Equal("Pick a day.", d.Error.Text);
            Assert.True(d.Error.IsVisible);
            Assert.Equal("Pick a day.", A11y.LastAnnouncement);
            Press(d, Key.Escape);
        });
        Assert.Null(result);
    }

    [AvaloniaFact]
    public void Reminder_quick_choices_in_the_morning()
    {
        var result = PickReminder(null, new DateTime(2030, 6, 20), d =>
        {
            Assert.Equal("Add reminder", d.Title);
            Assert.Equal(new object[] { "In 1 hour", "This evening", "Tomorrow 9:00", "Thu 20 Jun 9:00" }, Quick(d).Select(b => b.Content!));
            Assert.True(Named<Grid>(d, "TimeRow").IsVisible);
            Assert.True(d.Time.IsFocused);
            Assert.Equal(new DateTime(2030, 6, 20), d.Calendar.SelectedDate); // starts on the due date
            Click(Quick(d)[0]);
        });
        Assert.Equal(new DateTime(2030, 6, 12, 11, 15, 0), result); // seconds dropped
    }

    [AvaloniaTheory]
    [InlineData(1, "2030-06-12 18:00")]
    [InlineData(2, "2030-06-13 09:00")]
    [InlineData(3, "2030-06-20 09:00")]
    public void Other_reminder_quick_choices(int button, string expected)
    {
        var result = PickReminder(null, new DateTime(2030, 6, 20), d => Click(Quick(d)[button]));
        Assert.Equal(DateTime.Parse(expected), result);
    }

    [AvaloniaFact]
    public void In_the_evening_there_is_no_this_evening_and_no_chip_for_tomorrow_or_past_due_dates()
    {
        DateDialog.Clock = () => new DateTime(2030, 6, 12, 20, 0, 0);
        PickReminder(null, new DateTime(2030, 6, 13), d =>
        {
            Assert.Equal(new object[] { "In 1 hour", "Tomorrow 9:00" }, Quick(d).Select(b => b.Content!));
            Cancel(d);
        });
        PickReminder(null, new DateTime(2030, 6, 1), d =>
        {
            Assert.Equal(new object[] { "In 1 hour", "Tomorrow 9:00" }, Quick(d).Select(b => b.Content!));
            Cancel(d);
        });
    }

    [AvaloniaFact]
    public void Typing_a_time_and_saving()
    {
        var result = PickReminder(new DateTime(2030, 6, 14, 8, 30, 0), null, d =>
        {
            Assert.Equal("Change reminder", d.Title);
            Assert.Equal("08:30", d.Time.Text); // the time being changed is filled in
            d.Time.Text = "17.45";
            Click(Named<Button>(d, "SaveButton"));
        });
        Assert.Equal(new DateTime(2030, 6, 14, 17, 45, 0), result);
    }

    [AvaloniaFact]
    public void A_new_reminder_starts_with_an_empty_time_and_needs_one()
    {
        var result = PickReminder(null, new DateTime(2030, 6, 20), d =>
        {
            Assert.Equal("", d.Time.Text ?? ""); // not 00:00 from the due date
            Assert.Equal("e.g. 9:30 or 17:00", d.Time.PlaceholderText);
            d.ClickSave();
            Assert.Equal("Enter a time like 9:30 or 17:00.", d.Error.Text);
            Cancel(d);
        });
        Assert.Null(result);
    }

    [AvaloniaFact]
    public void Invalid_and_past_times_are_explained()
    {
        var result = PickReminder(null, null, d =>
        {
            d.Time.Text = "25:00";
            Assert.False(d.Error.IsVisible); // not while typing…
            d.ClickSave();
            Assert.Equal("Enter a time like 9:30 or 17:00.", d.Error.Text); // …only on Save
            d.Time.Text = "9:00"; // today 9:00 is before 10:15
            d.ClickSave();
            Assert.Equal("That time has already passed.", d.Error.Text);
            d.Time.Text = "11:00";
            Assert.False(d.Error.IsVisible); // fixed while typing: the error goes away
            Cancel(d);
        });
        Assert.Null(result);
    }

    [AvaloniaFact]
    public void Text_size_scales_the_date_dialog()
    {
        A11y.TextScaleSource = () => 1.25;
        A11y.RefreshTextScale();
        PickDue(null, d =>
        {
            Assert.IsType<ScaleTransform>(Named<LayoutTransformControl>(d, "Scaler").LayoutTransform);
            Cancel(d);
        });
    }
}
