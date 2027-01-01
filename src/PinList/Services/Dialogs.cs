using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace PinList;

public enum DialogButtonKind { Normal, Accent, Danger }

/// <summary>Every dialog the app shows. Tests replace <see cref="Dialogs.Current"/> to answer them.</summary>
public interface IDialogs
{
    /// <summary>Returns the index of the clicked button, or -1 for Esc.</summary>
    Task<int> Choose(Window? owner, string title, string message, int defaultIndex, params (string text, DialogButtonKind kind)[] buttons);

    /// <summary>A new version and what's new in it. Returns true for Get it.</summary>
    Task<bool> ShowUpdate(Window? owner, UpdateInfo update);

    /// <summary>What's new in <paramref name="version"/> (the installed one), with a Close button.</summary>
    Task ShowReleaseNotes(Window? owner, Version version, string? notes);

    /// <summary>The licenses of everything inside PinList, with a Close button.</summary>
    Task ShowLicenses(Window? owner);

    Task<DateTime?> PickDueDate(Window owner, DateTime? current);
    Task<DateTime?> PickReminder(Window owner, DateTime? current, DateTime? dueDate);

    /// <summary>Returns the chosen path, or null if cancelled.</summary>
    Task<string?> SaveFile(Window? owner, string title, string fileName);

    /// <summary>Returns the chosen path, or null if cancelled.</summary>
    Task<string?> OpenFile(Window? owner, string title);

    /// <summary>
    /// "Finish signing in to Google in your browser. [Cancel]" while <paramref name="signIn"/> runs; Cancel cancels
    /// its token. Returns what the sign-in returned.
    /// </summary>
    Task<bool> WaitForSignIn(Window? owner, Func<System.Threading.CancellationToken, Task<bool>> signIn);

    /// <summary>
    /// "Downloading PinList x.y.z" with a progress bar and Cancel while <paramref name="download"/> runs. Returns
    /// the path of the file, or null if cancelled. A failed download throws.
    /// </summary>
    /// <param name="restarts">PinList closes and starts again when it's done (otherwise Setup opens).</param>
    Task<string?> WaitForDownload(Window? owner, Version version, bool restarts,
                                  Func<IProgress<double>, System.Threading.CancellationToken, Task<string>> download);
}

/// <summary>The real dialogs.</summary>
public sealed class AppDialogs : IDialogs
{
    public Task<int> Choose(Window? owner, string title, string message, int defaultIndex, params (string text, DialogButtonKind kind)[] buttons) =>
        ConfirmDialog.Choose(owner, title, message, defaultIndex, buttons);

    public Task<bool> ShowUpdate(Window? owner, UpdateInfo update) => ConfirmDialog.ShowUpdate(owner, update);

    public Task ShowReleaseNotes(Window? owner, Version version, string? notes) =>
        ConfirmDialog.ShowReleaseNotes(owner, version, notes);

    public Task ShowLicenses(Window? owner) => ConfirmDialog.ShowLicenses(owner);

    public Task<DateTime?> PickDueDate(Window owner, DateTime? current) => DateDialog.PickDueDate(owner, current);

    public Task<DateTime?> PickReminder(Window owner, DateTime? current, DateTime? dueDate) => DateDialog.PickReminder(owner, current, dueDate);

    public Task<bool> WaitForSignIn(Window? owner, Func<System.Threading.CancellationToken, Task<bool>> signIn) =>
        SignInDialog.Run(owner, signIn);

    public Task<string?> WaitForDownload(Window? owner, Version version, bool restarts,
                                         Func<IProgress<double>, System.Threading.CancellationToken, Task<string>> download) =>
        DownloadDialog.Run(owner, version, restarts, download);

    static readonly FilePickerFileType Json = new("PinList data") { Patterns = new[] { "*.json" } };

    public async Task<string?> SaveFile(Window? owner, string title, string fileName)
    {
        var file = await StorageOf(owner).SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = title,
            SuggestedFileName = fileName,
            DefaultExtension = "json",
            FileTypeChoices = new[] { Json },
        });
        return file?.TryGetLocalPath();
    }

    public async Task<string?> OpenFile(Window? owner, string title)
    {
        var files = await StorageOf(owner).OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            FileTypeFilter = new[] { Json, FilePickerFileTypes.All },
        });
        return files.FirstOrDefault()?.TryGetLocalPath();
    }

    /// <summary>File pickers need a window; without an owner any open PinList window will do.</summary>
    static IStorageProvider StorageOf(Window? owner) =>
        (owner ?? App.Instance.AnyWindow()).StorageProvider;
}

public static class Dialogs
{
    public static IDialogs Current { get; set; } = new AppDialogs();

    /// <summary>Cancel / dangerous action (e.g. "Delete"). Returns true if confirmed.</summary>
    public static async Task<bool> Ask(Window? owner, string title, string message, string okText) =>
        await Current.Choose(owner, title, message, 1, ("Cancel", DialogButtonKind.Normal), (okText, DialogButtonKind.Danger)) == 1;

    /// <summary>A message with an OK button.</summary>
    public static Task Info(Window? owner, string title, string message) =>
        Current.Choose(owner, title, message, 0, ("OK", DialogButtonKind.Accent));
}
