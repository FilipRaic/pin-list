using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Controls;

namespace PinList;

/// <summary>Shown while a new version downloads: how far it is, and Cancel.</summary>
static class DownloadDialog
{
    /// <summary>Returns the path of the downloaded file, or null if the user cancelled. A failed download throws.</summary>
    public static async Task<string?> Run(Window? owner, Version version, bool restarts,
                                          Func<IProgress<double>, CancellationToken, Task<string>> download)
    {
        using var cancel = new CancellationTokenSource();
        var bar = new ProgressBar { Minimum = 0, Maximum = 1, IsIndeterminate = true }; // moves until the first bytes arrive
        AutomationProperties.SetName(bar, "Download progress");
        var dlg = new ConfirmDialog($"Downloading PinList {version}",
            restarts ? "When it's done, PinList closes and starts again with the new version."
                     : "When it's done, Setup opens and installs it.",
            new[] { ("Cancel", DialogButtonKind.Normal) }, 0, bar);
        var shown = DialogHost.Run(dlg, owner);

        var progress = new Progress<double>(done =>
        {
            bar.IsIndeterminate = false;
            bar.Value = done;
        });
        var work = download(progress, cancel.Token);
        if (await Task.WhenAny(shown, work) == shown) cancel.Cancel(); // Cancel or Esc
        else dlg.Close();
        try
        {
            var path = await work;
            return cancel.IsCancellationRequested ? null : path;
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested) { return null; }
    }
}
