using Xunit;

namespace PinList.Tests;

/// <summary>Whether this PinList was installed by Setup, how Setup is started, and its leftover file.</summary>
public sealed class UpdateInstallerTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "PinListTests", Guid.NewGuid().ToString("N"));
    readonly string _realFolder = UpdateInstaller.Folder;

    public UpdateInstallerTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        UpdateInstaller.Folder = _realFolder;
        try { Directory.Delete(_dir, true); } catch { }
    }

    [Fact]
    public void Installed_means_that_Setup_s_uninstaller_is_next_to_the_exe()
    {
        var exe = Path.Combine(_dir, "PinList.exe");
        Assert.False(UpdateInstaller.IsInstalled(exe)); // e.g. an old PinList.exe in Downloads
        File.WriteAllText(Path.Combine(_dir, "unins000.exe"), "");
        Assert.True(UpdateInstaller.IsInstalled(exe));
        Assert.False(UpdateInstaller.IsInstalled(null)); // the path isn't known
    }

    [Fact]
    public void An_update_asks_nothing_and_a_first_install_shows_the_wizard()
    {
        Assert.Equal("/SILENT /SUPPRESSMSGBOXES /NORESTART /START=1", UpdateInstaller.Arguments(installed: true));
        Assert.Equal("", UpdateInstaller.Arguments(installed: false));
    }

    [Fact]
    public void The_leftover_installer_is_deleted_unless_it_still_runs()
    {
        UpdateInstaller.Folder = Path.Combine(_dir, "setup");
        UpdateInstaller.CleanUp(); // nothing there: fine

        Directory.CreateDirectory(UpdateInstaller.Folder);
        var file = Path.Combine(UpdateInstaller.Folder, "PinList-Setup-2.3.0.exe");
        using (new FileStream(file, FileMode.Create, FileAccess.Write, FileShare.None))
            UpdateInstaller.CleanUp(); // Setup is still finishing: the next start deletes it
        Assert.True(File.Exists(file));

        UpdateInstaller.CleanUp();
        Assert.False(Directory.Exists(UpdateInstaller.Folder));
    }
}
