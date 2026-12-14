using System.Net.Http.Headers;
using System.Text.Json;

namespace PocketArchive.Core;

public sealed class PocketApiClient
{
    private const string BaseUrl = "https://public.heypocketai.com/api/v1/";
    private readonly HttpClient _http;

    public PocketApiClient(string apiKey, TimeSpan timeout)
    {
        _http = new HttpClient
        {
            BaseAddress = new Uri(BaseUrl),
            Timeout = timeout
        };

        _http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", apiKey);
    }

    public async Task<List<JsonElement>> ListAllRecordingsAsync(CancellationToken cancellationToken)
    {
        var all = new List<JsonElement>();
        var page = 1;

        while (true)
        {
            using var response = await _http.GetAsync(
                $"public/recordings?page={page}&limit=100",
                cancellationToken);

            response.EnsureSuccessStatusCode();

            using var doc = JsonDocument.Parse(
                await response.Content.ReadAsStringAsync(cancellationToken));

            var root = doc.RootElement;

            if (!root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
                break;

            foreach (var item in data.EnumerateArray())
                all.Add(item.Clone());

            var hasMore =
                root.TryGetProperty("pagination", out var pagination) &&
                pagination.TryGetProperty("has_more", out var hm) &&
                hm.GetBoolean();

            if (!hasMore)
                break;

            page++;
        }

        return all;
    }

    public async Task<JsonElement> GetRecordingAsync(string id, CancellationToken cancellationToken)
    {
        using var response = await _http.GetAsync(
            $"public/recordings/{Uri.EscapeDataString(id)}?include_transcript=true&include_summarizations=true",
            cancellationToken);

        response.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(cancellationToken));

        var root = doc.RootElement;

        if (!root.TryGetProperty("data", out var data))
            throw new InvalidDataException($"Pocket response for {id} did not contain data.");

        return data.Clone();
    }
}
