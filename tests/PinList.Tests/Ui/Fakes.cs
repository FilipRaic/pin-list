using Avalonia.Controls;

namespace PinList.Tests;

/// <summary>Tray icon that records reminders and lets tests "click" them.</summary>
public sealed class FakeTray : ITrayIcon
{
    public readonly List<(string title, string text)> Notifications = new();
    public IReadOnlyList<TrayEntry> Menu = Array.Empty<TrayEntry>();
    public bool Disposed;

    public event Action? LeftClick;
    public event Action? RightClick;

    Action? _reminderClick;

    public void ShowReminder(string title, string text, Action onClick)
    {
        Notifications.Add((title, text));
        _reminderClick = onClick;
    }
    public void SetMenu(IReadOnlyList<TrayEntry> entries) => Menu = entries;
    public void Dispose() => Disposed = true;

    public void ClickLeft() => LeftClick?.Invoke();
    public void ClickRight() => RightClick?.Invoke();
    /// <summary>Clicks the last reminder.</summary>
    public void ClickNotification() => _reminderClick?.Invoke();
}

/// <summary>Dialogs answered by the test. Every dialog that was shown is recorded.</summary>
public sealed class FakeDialogs : IDialogs
{
    public readonly List<string> Shown = new();

    /// <summary>Answer for Choose (gets the title; returns the button index). Default: Esc.</summary>
    public Func<string, int> ChooseAnswer = _ => -1;
    /// <summary>Answer for ShowUpdate: true is Get it. Default: Later.</summary>
    public bool UpdateAnswer;
    public DateTime? DueDateAnswer;
    public DateTime? ReminderAnswer;
    public string? SaveFileAnswer;
    public string? OpenFileAnswer;
    /// <summary>True: the user clicks Cancel in the download window (the download never runs).</summary>
    public bool CancelDownload;

    public void Reset()
    {
        Shown.Clear();
        ChooseAnswer = _ => -1;
        UpdateAnswer = false;
        DueDateAnswer = ReminderAnswer = null;
        SaveFileAnswer = OpenFileAnswer = null;
        CancelDownload = false;
    }

    public Task<int> Choose(Window? owner, string title, string message, int defaultIndex, params (string text, DialogButtonKind kind)[] buttons)
    {
        Shown.Add($"{title}: {message}");
        return Task.FromResult(ChooseAnswer(title));
    }

    public Task<bool> ShowUpdate(Window? owner, UpdateInfo update)
    {
        Shown.Add($"update: {update.Version}");
        return Task.FromResult(UpdateAnswer);
    }

    /// <summary>The notes the last ShowReleaseNotes got.</summary>
    public string? NotesShown;

    public Task ShowReleaseNotes(Window? owner, Version version, string? notes)
    {
        Shown.Add($"release notes: {version.ToString(3)}");
        NotesShown = notes;
        return Task.CompletedTask;
    }

    public Task ShowLicenses(Window? owner)
    {
        Shown.Add("licenses");
        return Task.CompletedTask;
    }

    public Task<DateTime?> PickDueDate(Window owner, DateTime? current)
    {
        Shown.Add("due date");
        return Task.FromResult(DueDateAnswer);
    }

    public Task<DateTime?> PickReminder(Window owner, DateTime? current, DateTime? dueDate)
    {
        Shown.Add("reminder");
        return Task.FromResult(ReminderAnswer);
    }

    public Task<string?> SaveFile(Window? owner, string title, string fileName)
    {
        Shown.Add("save: " + fileName);
        return Task.FromResult(SaveFileAnswer);
    }

    public Task<string?> OpenFile(Window? owner, string title)
    {
        Shown.Add("open");
        return Task.FromResult(OpenFileAnswer);
    }

    /// <summary>The user finishes in the browser right away (what the sign-in itself returns decides).</summary>
    public Task<bool> WaitForSignIn(Window? owner, Func<CancellationToken, Task<bool>> signIn)
    {
        Shown.Add("waiting for sign-in");
        return signIn(CancellationToken.None);
    }

    public async Task<string?> WaitForDownload(Window? owner, Version version, bool restarts,
                                               Func<IProgress<double>, CancellationToken, Task<string>> download)
    {
        Shown.Add($"download: {version}{(restarts ? ", then restart" : "")}");
        return CancelDownload ? null : await download(new Progress<double>(), CancellationToken.None);
    }
}
