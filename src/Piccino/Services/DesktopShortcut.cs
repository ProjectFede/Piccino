using System.Runtime.Versioning;

namespace Piccino.Services;

public class DesktopShortcut(IConfiguration configuration, IWebHostEnvironment environment)
{
    private readonly string _programPath = Path.Combine(AppContext.BaseDirectory, "Piccino.exe");
    private readonly string _shortcutPath = Path.Combine(
        configuration["DesktopPath"] ?? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        "Piccino.lnk");

    public bool CanCreate => OperatingSystem.IsWindows() && File.Exists(_programPath) && !File.Exists(_shortcutPath);

    [SupportedOSPlatform("windows")]
    public void Create()
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", throwOnError: true)!)!;
        var shortcut = shell.CreateShortcut(_shortcutPath);
        shortcut.TargetPath = _programPath;
        shortcut.WorkingDirectory = environment.ContentRootPath;
        shortcut.WindowStyle = 7;
        shortcut.Description = "Apri Piccino";
        shortcut.Save();
    }
}
