using System.Diagnostics;
using System.Security.Principal;
using System.ServiceProcess;
using PocketArchive.Core;

namespace PocketArchive.Tray;

internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        try
        {
            if (args.Length == 1)
            {
                if (!IsAdministrator())
                    throw new UnauthorizedAccessException("This operation requires administrator approval.");
                Execute(args[0]);
                return;
            }
            using var mutex = new Mutex(true, @"Local\PocketArchive.Tray", out var first);
            if (first) Application.Run(new TrayContext());
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Pocket Archive", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
    private static bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }
    internal static void Request(string action)
    {
        try
        {
            if (IsAdministrator()) Execute(action);
            else Process.Start(new ProcessStartInfo(Environment.ProcessPath!, action)
                { UseShellExecute = true, Verb = "runas" });
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Pocket Archive", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
    private static void Execute(string action)
    {
        switch (action)
        {
            case "--settings":
                using (var form = new SettingsForm())
                {
                    if (form.ShowDialog() == DialogResult.OK)
                        File.WriteAllText(AppPaths.SyncRequestFile, DateTimeOffset.UtcNow.ToString("O"));
                }
                break;
            case "--archive":
            case "--logs":
                var path = action == "--archive" ? ArchiveSettings.Load().ArchiveRoot : AppPaths.LogDirectory;
                Directory.CreateDirectory(path);
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
                break;
            case "--start":
            case "--sync":
            case "--stop":
                using (var service = new ServiceController("PocketArchive"))
                {
                    if (action == "--stop")
                    {
                        if (service.Status != ServiceControllerStatus.Stopped)
                        {
                            service.Stop();
                            service.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(30));
                        }
                    }
                    else
                    {
                        if (action == "--sync")
                            File.WriteAllText(AppPaths.SyncRequestFile, DateTimeOffset.UtcNow.ToString("O"));
                        if (service.Status == ServiceControllerStatus.Stopped)
                        {
                            service.Start();
                            service.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(30));
                        }
                    }
                }
                break;
            default:
                throw new ArgumentException("Unknown command.");
        }
    }
}
