using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PocketArchive.Core;

public sealed class ArchiveWriter
{
    public string WriteRecording(JsonElement recording, ArchiveSettings settings, RecordingState? existing)
    {
        var id = Required(recording, "id");
        var title = Optional(recording, "title") ?? "Untitled";
        var recordingAtText = Optional(recording, "recording_at")
                              ?? Optional(recording, "created_at")
                              ?? DateTimeOffset.UtcNow.ToString("O");

        var recordingAt = DateTimeOffset.TryParse(recordingAtText, out var parsed)
            ? parsed
            : DateTimeOffset.UtcNow;

        var directory = existing?.LocalDirectory;
        if (string.IsNullOrWhiteSpace(directory))
        {
            directory = Path.Combine(
                settings.ArchiveRoot,
                recordingAt.ToString("yyyy"),
                recordingAt.ToString("MM"),
                $"{recordingAt:yyyy-MM-dd HHmm} - {Sanitise(title)}");
        }

        Directory.CreateDirectory(directory);

        var summaryPath = Path.Combine(directory, "Summary.md");
        var transcriptPath = Path.Combine(directory, "Transcript.md");
        var metadataPath = Path.Combine(directory, "Metadata.json");

        if (settings.KeepHistory && existing is not null &&
            (File.Exists(summaryPath) || File.Exists(transcriptPath) || File.Exists(metadataPath)))
        {
            var historyDir = Path.Combine(
                directory,
                "History",
                DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH-mm-ssZ"));

            Directory.CreateDirectory(historyDir);
            CopyIfExists(summaryPath, Path.Combine(historyDir, "Summary.md"));
            CopyIfExists(transcriptPath, Path.Combine(historyDir, "Transcript.md"));
            CopyIfExists(metadataPath, Path.Combine(historyDir, "Metadata.json"));
        }

        AtomicWrite(summaryPath, BuildSummary(recording));
        AtomicWrite(transcriptPath, BuildTranscript(recording, recordingAt));
        AtomicWrite(metadataPath, JsonSerializer.Serialize(recording, JsonOptions));

        return directory;
    }

    private static string BuildSummary(JsonElement recording)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Summary");
        sb.AppendLine();

        if (recording.TryGetProperty("summarizations", out var summaries) &&
            summaries.ValueKind is not JsonValueKind.Null and not JsonValueKind.Undefined)
        {
            var markdown = FindMarkdown(summaries);
            if (!string.IsNullOrWhiteSpace(markdown))
                sb.AppendLine(markdown.Trim());
            else
                sb.AppendLine(JsonSerializer.Serialize(summaries, JsonOptions));
        }
        else
        {
            sb.AppendLine("_No summary was available from Pocket when this version was archived._");
        }

        return sb.ToString();
    }

    private static string? FindMarkdown(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var name in new[] { "markdown", "summary_markdown", "summary", "content", "text" })
            {
                if (element.TryGetProperty(name, out var value) &&
                    value.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(value.GetString()))
                    return value.GetString();
            }

            foreach (var prop in element.EnumerateObject())
            {
                var nested = FindMarkdown(prop.Value);
                if (!string.IsNullOrWhiteSpace(nested))
                    return nested;
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                var nested = FindMarkdown(item);
                if (!string.IsNullOrWhiteSpace(nested))
                    return nested;
            }
        }

        return null;
    }

    private static string BuildTranscript(JsonElement recording, DateTimeOffset recordingAt)
    {
        var id = Required(recording, "id");
        var title = Optional(recording, "title") ?? "Untitled";

        var sb = new StringBuilder();
        sb.AppendLine("# Transcript");
        sb.AppendLine();
        sb.AppendLine($"**Recording:** {title}  ");
        sb.AppendLine($"**Recorded:** {recordingAt:dd MMMM yyyy HH:mm zzz}  ");
        sb.AppendLine($"**Pocket ID:** {id}");
        sb.AppendLine();

        if (!recording.TryGetProperty("transcript", out var transcript) ||
            transcript.ValueKind == JsonValueKind.Null ||
            !transcript.TryGetProperty("segments", out var segments) ||
            segments.ValueKind != JsonValueKind.Array)
        {
            sb.AppendLine("_No transcript was available from Pocket when this version was archived._");
            return sb.ToString();
        }

        foreach (var segment in segments.EnumerateArray())
        {
            var start = segment.TryGetProperty("start", out var s) && s.TryGetDouble(out var seconds)
                ? seconds
                : 0;

            var speaker = Optional(segment, "speakerName")
                          ?? Optional(segment, "speaker")
                          ?? "Speaker";

            var text = Optional(segment, "text")
                       ?? Optional(segment, "originalText")
                       ?? "";

            var ts = TimeSpan.FromSeconds(Math.Max(0, start));
            sb.AppendLine($"[{ts:hh\\:mm\\:ss}] {speaker}:");
            sb.AppendLine(text.Trim());
            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static string Sanitise(string value)
    {
        var invalid = new string(Path.GetInvalidFileNameChars());
        var result = Regex.Replace(value, $"[{Regex.Escape(invalid)}]", "_");
        result = Regex.Replace(result, @"\s+", " ").Trim();
        if (result.Length > 100)
            result = result[..100].Trim();
        return string.IsNullOrWhiteSpace(result) ? "Untitled" : result;
    }

    private static void AtomicWrite(string path, string content)
    {
        var temp = path + ".tmp";
        File.WriteAllText(temp, content, new UTF8Encoding(false));
        File.Move(temp, path, true);
    }

    private static void CopyIfExists(string source, string destination)
    {
        if (File.Exists(source))
            File.Copy(source, destination, true);
    }

    private static string Required(JsonElement e, string name) =>
        Optional(e, name) ?? throw new InvalidDataException($"Missing required Pocket field '{name}'.");

    private static string? Optional(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString()
            : null;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };
}
