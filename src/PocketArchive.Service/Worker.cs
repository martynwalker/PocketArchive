using PocketArchive.Core;

namespace PocketArchive.Service;

public sealed class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;

    public Worker(ILogger<Worker> logger)
    {
        _logger = logger;
        AppPaths.Ensure();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Pocket Archive service started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunSync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Pocket Archive sync failed.");
                FileLogger.Write("ERROR: " + ex);
            }

            var settings = ArchiveSettings.Load();
            var delay = TimeSpan.FromMinutes(Math.Clamp(settings.PollMinutes, 1, 1440));
            var until = DateTimeOffset.UtcNow + delay;

            while (DateTimeOffset.UtcNow < until && !stoppingToken.IsCancellationRequested)
            {
                if (File.Exists(AppPaths.SyncRequestFile))
                {
                    try { File.Delete(AppPaths.SyncRequestFile); } catch { }
                    break;
                }

                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }

        _logger.LogInformation("Pocket Archive service stopped.");
    }

    private async Task RunSync(CancellationToken token)
    {
        try
        {
            if (File.Exists(AppPaths.SyncRequestFile))
                File.Delete(AppPaths.SyncRequestFile);
        }
        catch { }

        var engine = new SyncEngine(message =>
        {
            _logger.LogInformation("{Message}", message);
            FileLogger.Write(message);
        });

        await engine.RunAsync(token);
    }
}

internal static class FileLogger
{
    private static readonly object Gate = new();

    public static void Write(string message)
    {
        AppPaths.Ensure();

        lock (Gate)
        {
            var path = Path.Combine(
                AppPaths.LogDirectory,
                $"PocketArchive-{DateTime.UtcNow:yyyy-MM-dd}.log");

            File.AppendAllText(
                path,
                $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}] {message}{Environment.NewLine}");
        }
    }
}
