using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text.Json;
using PocketArchive.Core;

namespace PocketArchive.Tray;

// The service configuration, secret and state stay administrator/LocalService-only.
// The selected Windows user receives a non-secret settings view and folder access.
internal sealed record SettingsView(string ArchiveRoot, int PollMinutes, bool KeepHistory, bool KeyConfigured);

internal static class SettingsAccess
{
    private static readonly SecurityIdentifier LocalService = new(WellKnownSidType.LocalServiceSid, null);
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static string ViewPath(SecurityIdentifier user) => Path.Combine(AppPaths.ProgramData, "ui-" + user.Value + ".json");

    public static SettingsView? ReadView()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var user = identity.User ?? throw new InvalidOperationException("Cannot identify your Windows account.");
        try { return JsonSerializer.Deserialize<SettingsView>(File.ReadAllText(ViewPath(user))); }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    public static bool IsLegacyDefault(string path) =>
        Same(path, Path.Combine(AppPaths.ProgramData, "Archive")) || Same(path, @"C:\Pocket Archive");

    private static string Canonical(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    private static bool Same(string a, string b) => string.Equals(Canonical(a), Canonical(b), StringComparison.OrdinalIgnoreCase);
    private static bool Within(string path, string root) =>
        Same(path, root) || Canonical(path).StartsWith(Canonical(root) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    private static void ValidateDestination(string path)
    {
        if (!Path.IsPathFullyQualified(path) || path.StartsWith(@"\\", StringComparison.Ordinal))
            throw new InvalidOperationException("Choose a dedicated folder on a local Windows drive. Network or user-mapped drives may be unavailable to the service.");
        var root = Path.GetPathRoot(path)!;
        if (new DriveInfo(root).DriveType != DriveType.Fixed)
            throw new InvalidOperationException("Choose a fixed local drive.");
        if (Same(path, root) || Within(path, Environment.GetFolderPath(Environment.SpecialFolder.Windows)) ||
            Within(path, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)) ||
            Within(path, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)) ||
            (Within(path, AppPaths.ProgramData) && !Same(path, Path.Combine(AppPaths.ProgramData, "Archive"))))
            throw new InvalidOperationException("Choose a dedicated archive folder outside Windows, Program Files and the private service data directory.");
        // Do not give a service access to an entire drive/profile or follow junctions.
        var dir = new DirectoryInfo(path);
        if (dir.Name.Equals("Documents", StringComparison.OrdinalIgnoreCase) || dir.Name.Equals("Users", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Choose a dedicated subfolder, such as Documents\\Pocket Archive.");
        for (DirectoryInfo? current = dir; current is not null; current = current.Parent)
            if (current.Exists && current.LinkTarget is not null)
                throw new InvalidOperationException("Symbolic links and junctions in the archive path are not supported. Select the actual local folder.");
    }

    private static void GrantDirectory(string path, SecurityIdentifier sid, FileSystemRights rights)
    {
        var dir = Directory.CreateDirectory(path);
        var acl = dir.GetAccessControl(AccessControlSections.Access);
        acl.SetAccessRule(new FileSystemAccessRule(sid, rights, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
            PropagationFlags.None, AccessControlType.Allow));
        dir.SetAccessControl(acl);
    }

    private static void GrantTraverse(SecurityIdentifier sid)
    {
        var dir = new DirectoryInfo(AppPaths.ProgramData);
        var acl = dir.GetAccessControl(AccessControlSections.Access);
        acl.SetAccessRule(new FileSystemAccessRule(sid, FileSystemRights.Traverse | FileSystemRights.ReadAttributes | FileSystemRights.ReadPermissions,
            InheritanceFlags.None, PropagationFlags.None, AccessControlType.Allow));
        dir.SetAccessControl(acl);
    }

    private static void WriteView(SecurityIdentifier user, ArchiveSettings settings)
    {
        var path = ViewPath(user);
        var tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(tmp, JsonSerializer.Serialize(new SettingsView(settings.ArchiveRoot, settings.PollMinutes,
                settings.KeepHistory, File.Exists(AppPaths.SecretFile)), JsonOptions));
            var info = new FileInfo(tmp);
            var acl = info.GetAccessControl(AccessControlSections.Access);
            acl.SetAccessRule(new FileSystemAccessRule(user, FileSystemRights.Read, AccessControlType.Allow));
            info.SetAccessControl(acl);
            File.Move(tmp, path, true);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }

    public static int Apply(SecurityIdentifier user, ArchiveSettings proposed, string newKey, bool moveArchive)
    {
        var old = ArchiveSettings.Load();
        var destination = Canonical(proposed.ArchiveRoot);
        ValidateDestination(destination);
        proposed.ArchiveRoot = destination;
        var changed = !Same(old.ArchiveRoot, destination);
        if (changed && (Within(destination, old.ArchiveRoot) || Within(old.ArchiveRoot, destination)))
            throw new InvalidOperationException("The old and new archive folders must not contain one another.");
        if (changed && !moveArchive)
            throw new InvalidOperationException("Archive relocation must be confirmed.");

        using var service = new ServiceController("PocketArchive");
        service.Refresh();
        var restart = service.Status == ServiceControllerStatus.Running;
        if (!restart && service.Status != ServiceControllerStatus.Stopped)
            throw new InvalidOperationException("Wait until the service finishes starting or stopping.");
        if (restart)
        {
            service.Stop();
            service.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(45));
        }

        var snapshots = new Dictionary<string, byte[]?>();
        var committed = false;
        try
        {
            foreach (var path in new[] { AppPaths.SettingsFile, AppPaths.StateFile, AppPaths.SecretFile })
                snapshots[path] = File.Exists(path) ? File.ReadAllBytes(path) : null;

            GrantDirectory(destination, LocalService, FileSystemRights.Modify);
            GrantDirectory(destination, user, FileSystemRights.Modify);
            GrantDirectory(AppPaths.LogDirectory, user, FileSystemRights.ReadAndExecute);
            GrantTraverse(user);
            int copied = 0;
            if (changed)
            {
                if (Directory.Exists(old.ArchiveRoot))
                    copied = CopyArchive(old.ArchiveRoot, destination);
                // Preserve and rebase all indexed recording paths, including recordings no longer in Pocket.
                StateStore.RelocateArchive(old.ArchiveRoot, destination);
            }
            proposed.Save();
            if (!string.IsNullOrWhiteSpace(newKey)) DpapiSecretStore.SaveApiKey(newKey);
            WriteView(user, proposed);
            committed = true;
            File.WriteAllText(AppPaths.SyncRequestFile, DateTimeOffset.UtcNow.ToString("O"));
            return copied;
        }
        catch
        {
            if (!committed)
                foreach (var (path, bytes) in snapshots)
                {
                    if (bytes is null) { if (File.Exists(path)) File.Delete(path); }
                    else File.WriteAllBytes(path, bytes);
                }
            throw;
        }
        finally
        {
            if (restart)
            {
                service.Refresh();
                if (service.Status == ServiceControllerStatus.Stopped) service.Start();
                service.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(45));
            }
        }
    }

    // Never overwrite a different file or remove the source. Retry accepts identical copies.
    private static int CopyArchive(string source, string target)
    {
        var count = 0;
        foreach (var entry in new DirectoryInfo(source).EnumerateFileSystemInfos())
        {
            if (entry.LinkTarget is not null)
                throw new IOException("Archive migration found a link or junction: " + entry.FullName);
            var to = Path.Combine(target, entry.Name);
            if (entry is DirectoryInfo)
            {
                if (new DirectoryInfo(to).LinkTarget is not null) throw new IOException("Destination contains a link: " + to);
                Directory.CreateDirectory(to);
                count += CopyArchive(entry.FullName, to);
                continue;
            }
            if (new FileInfo(to).LinkTarget is not null) throw new IOException("Destination contains a link: " + to);
            if (File.Exists(to))
            {
                if (!EqualFiles(entry.FullName, to)) throw new IOException("A different file already exists at " + to + ". No original was removed.");
                continue;
            }
            var temp = to + "." + Guid.NewGuid().ToString("N") + ".copy";
            try
            {
                File.Copy(entry.FullName, temp, false);
                if (!EqualFiles(entry.FullName, temp)) throw new IOException("Copy verification failed: " + entry.FullName);
                File.Move(temp, to, false);
                count++;
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        return count;
    }

    private static bool EqualFiles(string a, string b)
    {
        using var left = File.OpenRead(a);
        using var right = File.OpenRead(b);
        return left.Length == right.Length && SHA256.HashData(left).AsSpan().SequenceEqual(SHA256.HashData(right));
    }
}
