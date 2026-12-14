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
            if (args.Length > 0)
            {
                if (!IsAdministrator())
                    throw new UnauthorizedAccessException("This operation requires administrator approval.");
                if (args.Length == 3 && args[0] == "--configure")
                {
                    var user = new SecurityIdentifier(args[1]);
                    using var form = new SettingsForm(user, args[2]);
                    form.ShowDialog();
                    return;
                }
                if (args.Length != 1) throw new ArgumentException("Unknown command.");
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

    internal static string DocumentsDefault()
    {
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if (string.IsNullOrWhiteSpace(documents))
            throw new InvalidOperationException("Windows could not resolve your Documents folder. Select a dedicated local archive folder.");
        return Path.Combine(documents, "Pocket Archive");
    }

    internal static void Configure()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            var sid = identity.User ?? throw new InvalidOperationException("Cannot identify the signed-in user.");
            var info = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = true };
            if (!IsAdministrator()) info.Verb = "runas";
            info.ArgumentList.Add("--configure");
            info.ArgumentList.Add(sid.Value);
            info.ArgumentList.Add(DocumentsDefault());
            Process.Start(info);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Pocket Archive", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    internal static void ViewSettings()
    {
        try
        {
            using var form = new SettingsForm(null, DocumentsDefault());
            form.ShowDialog();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Pocket Archive", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    internal static void OpenFolder(bool logs)
    {
        try
        {
            var view = SettingsAccess.ReadView();
            if (view is null)
            {
                MessageBox.Show("Open Settings and choose Change settings once to configure access for your Windows account.", "Pocket Archive", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var path = logs ? AppPaths.LogDirectory : view.ArchiveRoot;
            // Check access before launching the ordinary, non-elevated Explorer.
            using (var items = Directory.EnumerateFileSystemEntries(path).GetEnumerator()) items.MoveNext();
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show("Cannot open the folder. Check the folder and account in Settings.\n\n" + ex.Message, "Pocket Archive", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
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
