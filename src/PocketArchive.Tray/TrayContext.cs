using System.Diagnostics;
using System.ServiceProcess;
using PocketArchive.Core;

namespace PocketArchive.Tray;

public sealed class TrayContext : ApplicationContext
{
    private const string ServiceName = "PocketArchive";
    private readonly NotifyIcon _icon;
    private readonly ToolStripMenuItem _status;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly Icon _brandIcon;

    public TrayContext()
    {
        _brandIcon = BrandIcon.CreateTrayIcon();
        _status = new ToolStripMenuItem("Status: checking…") { Enabled = false };

        var menu = new ContextMenuStrip();
        menu.Items.Add(_status);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Start service", null, (_, _) => StartService());
        menu.Items.Add("Stop service", null, (_, _) => StopService());
        menu.Items.Add("Sync now", null, (_, _) => SyncNow());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Settings…", null, (_, _) => ShowSettings());
        menu.Items.Add("Open archive folder", null, (_, _) => OpenArchive());
        menu.Items.Add("Open log folder", null, (_, _) => OpenLogs());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit tray app", null, (_, _) => ExitThread());

        _icon = new NotifyIcon
        {
            Icon = _brandIcon,
            Text = "Pocket Archive (PA)",
            Visible = true,
            ContextMenuStrip = menu
        };

        _icon.DoubleClick += (_, _) => ShowSettings();

        _timer = new System.Windows.Forms.Timer { Interval = 5000 };
        _timer.Tick += (_, _) => RefreshStatus();
        _timer.Start();

        RefreshStatus();
    }

    protected override void ExitThreadCore()
    {
        _timer.Stop();
        _icon.Visible = false;
        _icon.Dispose();
        _brandIcon.Dispose();
        base.ExitThreadCore();
    }

    private void RefreshStatus()
    {
        try
        {
            using var service = new ServiceController(ServiceName);
            _status.Text = $"Status: {service.Status}";
            _icon.Text = $"Pocket Archive (PA) — {service.Status}";
        }
        catch
        {
            _status.Text = "Status: service not installed";
            _icon.Text = "Pocket Archive (PA) — service not installed";
        }
    }

    private void StartService() => Program.Request("--start");
    private void StopService() => Program.Request("--stop");
    private void SyncNow() => Program.Request("--sync");
    private void ShowSettings() => Program.Request("--settings");
    private static void OpenArchive() => Program.Request("--archive");
    private static void OpenLogs() => Program.Request("--logs");
}
