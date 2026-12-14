using System.Text.Json;

namespace PocketArchive.Core;

public sealed class SyncResult
{
    public int Seen { get; init; }
    public int Archived { get; init; }
    public int Failed { get; init; }
}

public sealed class SyncEngine
{
    private readonly Action<string> _log;

    public SyncEngine(Action<string> log)
    {
        _log = log;
    }

    public async Task<SyncResult> RunAsync(CancellationToken cancellationToken)
    {
        var settings = ArchiveSettings.Load();
        var apiKey = DpapiSecretStore.ReadApiKey();

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            _log("Pocket API key is not configured.");
            return new SyncResult();
        }

        Directory.CreateDirectory(settings.ArchiveRoot);

        var client = new PocketApiClient(
            apiKey,
            TimeSpan.FromSeconds(Math.Max(10, settings.RequestTimeoutSeconds)));

        var state = StateStore.Load();
        var writer = new ArchiveWriter();

        var recordings = await client.ListAllRecordingsAsync(cancellationToken);
        var archived = 0;
        var failed = 0;

        foreach (var item in recordings)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var id = GetString(item, "id")
                         ?? throw new InvalidDataException("Pocket list item has no id.");

                var updatedAt = GetString(item, "updated_at");

                if (!state.NeedsArchive(id, updatedAt))
                    continue;

                var details = await client.GetRecordingAsync(id, cancellationToken);
                var previous = state.TryGet(id);
                var localDir = writer.WriteRecording(details, settings, previous);

                state.Commit(new RecordingState
                {
                    Id = id,
                    UpdatedAt = GetString(details, "updated_at") ?? updatedAt,
                    LocalDirectory = localDir,
                    ArchivedAtUtc = DateTimeOffset.UtcNow
                });

                archived++;
                _log($"Archived: {id} -> {localDir}");
            }
            catch (Exception ex)
            {
                failed++;
                _log($"Recording failed: {ex.Message}");
            }
        }

        _log($"Sync complete. Seen={recordings.Count}, Archived={archived}, Failed={failed}");

        return new SyncResult
        {
            Seen = recordings.Count,
            Archived = archived,
            Failed = failed
        };
    }

    private static string? GetString(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString()
            : null;
}
