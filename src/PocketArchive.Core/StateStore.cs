using System.Text.Json;

namespace PocketArchive.Core;

public sealed class RecordingState
{
    public string Id { get; set; } = "";
    public string? UpdatedAt { get; set; }
    public string LocalDirectory { get; set; } = "";
    public DateTimeOffset ArchivedAtUtc { get; set; }
}

public sealed class StateStore
{
    private readonly Dictionary<string, RecordingState> _items;

    private StateStore(Dictionary<string, RecordingState> items)
    {
        _items = items;
    }

    public static StateStore Load()
    {
        AppPaths.Ensure();

        if (!File.Exists(AppPaths.StateFile))
            return new StateStore(new(StringComparer.Ordinal));

        var items = JsonSerializer.Deserialize<Dictionary<string, RecordingState>>(
                        File.ReadAllText(AppPaths.StateFile),
                        JsonOptions)
                    ?? new(StringComparer.Ordinal);

        return new StateStore(new Dictionary<string, RecordingState>(items, StringComparer.Ordinal));
    }

    public bool NeedsArchive(string id, string? updatedAt) =>
        !_items.TryGetValue(id, out var current) ||
        !string.Equals(current.UpdatedAt, updatedAt, StringComparison.Ordinal);

    public RecordingState? TryGet(string id) =>
        _items.TryGetValue(id, out var value) ? value : null;

    public static void RelocateArchive(string from, string to)
    {
        if (!File.Exists(AppPaths.StateFile)) return;
        var store = Load();
        var source = Path.TrimEndingDirectorySeparator(Path.GetFullPath(from));
        var target = Path.TrimEndingDirectorySeparator(Path.GetFullPath(to));
        foreach (var item in store._items.Values)
        {
            var current = Path.GetFullPath(item.LocalDirectory);
            if (!current.StartsWith(source + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new IOException("An indexed recording is outside the previous archive folder. No archive path was changed: " + current);
            var next = Path.Combine(target, Path.GetRelativePath(source, current));
            if (!Directory.Exists(next))
                throw new IOException("An indexed recording is missing from the copied archive: " + next);
            item.LocalDirectory = next;
        }
        store.Save();
    }

    private void Save()
    {
        var temp = AppPaths.StateFile + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(_items, JsonOptions));
        File.Move(temp, AppPaths.StateFile, true);
    }

    public void Commit(RecordingState state)
    {
        _items[state.Id] = state;
        Save();
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };
}
