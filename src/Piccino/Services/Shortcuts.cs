using System.Runtime.Versioning;

namespace Piccino.Services;

public class Shortcuts(IConfiguration configuration, IWebHostEnvironment environment)
{
    private readonly string _programPath = Path.Combine(AppContext.BaseDirectory, "Piccino.exe");
    private readonly string _desktopPath = Path.Combine(
        configuration["DesktopPath"] ?? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        "Piccino.lnk");
    private readonly string _startupPath = Path.Combine(
        configuration["StartupPath"] ?? Environment.GetFolderPath(Environment.SpecialFolder.Startup),
        "Piccino.lnk");

    public bool IsSupported => OperatingSystem.IsWindows() && File.Exists(_programPath);

    public bool IsOnDesktop => File.Exists(_desktopPath);

    public bool StartsWithWindows => File.Exists(_startupPath);

    [SupportedOSPlatform("windows")]
    public void AddToDesktop() => Create(_desktopPath);

    [SupportedOSPlatform("windows")]
    public void AddToStartup() => Create(_startupPath, "--OpenBrowser=false");

    public void RemoveFromStartup() => File.Delete(_startupPath);

    [SupportedOSPlatform("windows")]
    private void Create(string path, string arguments = "")
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", throwOnError: true)!)!;
        var shortcut = shell.CreateShortcut(path);
        shortcut.TargetPath = _programPath;
        shortcut.Arguments = arguments;
        shortcut.WorkingDirectory = environment.ContentRootPath;
        shortcut.WindowStyle = 7;
        shortcut.Description = "Open Piccino";
        shortcut.Save();
    }
}
