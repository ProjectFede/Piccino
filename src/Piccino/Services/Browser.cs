using System.ComponentModel;
using System.Diagnostics;

namespace Piccino.Services;

public class Browser
{
    private static readonly (Environment.SpecialFolder Folder, string Path)[] Programs =
    [
        (Environment.SpecialFolder.ProgramFilesX86, @"Microsoft\Edge\Application\msedge.exe"),
        (Environment.SpecialFolder.ProgramFiles, @"Microsoft\Edge\Application\msedge.exe"),
        (Environment.SpecialFolder.ProgramFiles, @"Google\Chrome\Application\chrome.exe"),
        (Environment.SpecialFolder.ProgramFilesX86, @"Google\Chrome\Application\chrome.exe"),
        (Environment.SpecialFolder.LocalApplicationData, @"Google\Chrome\Application\chrome.exe")
    ];

    public void OpenWindow(string url)
    {
        var program = OperatingSystem.IsWindows()
            ? Programs.Select(p => Path.Combine(Environment.GetFolderPath(p.Folder), p.Path)).FirstOrDefault(File.Exists)
            : null;
        if (program is null)
        {
            OpenPage(url);
            return;
        }

        Start(new(program, [$"--app={url}", "--window-size=1280,860"]), url);
    }

    public virtual void OpenPage(string url) => Start(new(url) { UseShellExecute = true }, url);

    private static void Start(ProcessStartInfo program, string url)
    {
        try
        {
            Process.Start(program);
        }
        catch (Win32Exception)
        {
            Console.WriteLine($"Open {url} in your browser.");
        }
    }
}
