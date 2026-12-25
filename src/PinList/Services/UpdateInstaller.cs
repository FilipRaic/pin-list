using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace PinList;

/// <summary>
/// Updates PinList on Windows with the new version's installer (PinList-Setup.exe, made by scripts/PinList.iss).
/// An installed PinList is updated in its folder without questions. A copy that was never installed (the single
/// PinList.exe of version 2.12 and older, a development build) gets the installer's normal wizard.
/// </summary>
static class UpdateInstaller
{
    /// <summary>Where the installer is downloaded to. Tests use their own folder.</summary>
    internal static string Folder { get; set; } = Path.Combine(Path.GetTempPath(), "PinList-Setup");

    // ---- What tests replace, so nothing is downloaded or run ----

    /// <summary>Downloads the installer of a version (reporting 0 to 1) and returns its path.</summary>
    internal static Func<UpdateInfo, IProgress<double>, CancellationToken, Task<string>> Download { get; set; } = DownloadFromGitHub;

    /// <summary>Starts the installer (path, arguments).</summary>
    internal static Action<string, string> Run { get; set; } = StartProcess;

    /// <summary>Whether this PinList was installed by its installer.</summary>
    internal static Func<bool> Installed { get; set; } = () => IsInstalled(Environment.ProcessPath);

    /// <summary>The installer puts its uninstaller next to the exe.</summary>
    internal static bool IsInstalled(string? exe) =>
        Path.GetDirectoryName(exe) is { } folder && File.Exists(Path.Combine(folder, "unins000.exe"));

    /// <summary>
    /// An installed PinList: only a progress window, and PinList starts again afterwards (/START is PinList's own
    /// parameter, see PinList.iss). Otherwise the wizard, where the user chooses the folder.
    /// </summary>
    internal static string Arguments(bool installed) =>
        installed ? "/SILENT /SUPPRESSMSGBOXES /NORESTART /START=1" : "";

    /// <summary>Deletes the installer of the last update. While it still runs, that waits for the next start.</summary>
    internal static void CleanUp()
    {
        try { Directory.Delete(Folder, true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { } // not there, or still running
    }

    [ExcludeFromCodeCoverage(Justification = "Downloads from GitHub; UpdateDownload is tested with fake HTTP.")]
    static Task<string> DownloadFromGitHub(UpdateInfo update, IProgress<double> progress, CancellationToken ct) =>
        UpdateDownload.Get(App.Http, update.SetupUrl!, update.SetupSha256!,
            Path.Combine(Folder, $"PinList-Setup-{update.Version}.exe"), progress, ct);

    [ExcludeFromCodeCoverage(Justification = "Runs the real installer.")]
    static void StartProcess(string path, string arguments) =>
        Process.Start(new ProcessStartInfo(path, arguments) { UseShellExecute = true, WorkingDirectory = Path.GetTempPath() });
}
