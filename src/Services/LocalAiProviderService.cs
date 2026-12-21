using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace GalaxyBudsStudio.Services;

public enum LocalAiKind { Ollama, LlamaServerOpenAi }

public sealed class LocalAiEndpointInfo
{
    public LocalAiKind Kind { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public string BaseUrl { get; init; } = string.Empty;
    public List<string> Models { get; init; } = [];
    public override string ToString() => DisplayName;
}

/// <summary>Discovers and calls explicitly local model servers only.</summary>
public sealed class LocalAiProviderService : IDisposable
{
    private static readonly (LocalAiKind Kind, string Name, string Url)[] Candidates =
    [
        (LocalAiKind.Ollama, "Ollama · 11434", "http://127.0.0.1:11434"),
        (LocalAiKind.LlamaServerOpenAi, "llama-server · 8080", "http://127.0.0.1:8080"),
        (LocalAiKind.LlamaServerOpenAi, "llama-server · 8081", "http://127.0.0.1:8081")
    ];

    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(90) };
    private readonly HttpClient _probe = new() { Timeout = TimeSpan.FromSeconds(2) };
    private Process? _ollamaProcess;

    /// <summary>
    /// Starts the locally installed Ollama server when it is not already responding.
    /// It never downloads or installs software/models and never contacts a remote host.
    /// </summary>
    public async Task<string> EnsureOllamaRunningAsync(CancellationToken cancellationToken = default)
    {
        if (await IsOllamaRespondingAsync(cancellationToken))
            return "Ollama פעיל במחשב.";

        var executable = FindOllamaExecutable();
        if (executable is null)
            return "Ollama לא מותקן או לא נמצא. התקן אותו מראש והורד מודל לפני עבודה ללא אינטרנט.";

        try
        {
            if (_ollamaProcess is null || _ollamaProcess.HasExited)
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = executable,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = Path.GetDirectoryName(executable) ?? Environment.CurrentDirectory
                };
                startInfo.ArgumentList.Add("serve");
                _ollamaProcess = Process.Start(startInfo);
            }

            // Ollama can take a few seconds to initialize its local HTTP listener.
            for (var attempt = 0; attempt < 24; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (await IsOllamaRespondingAsync(cancellationToken))
                    return "Ollama הופעל בהצלחה ופועל מקומית.";
                await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);
            }

            return "נמצא Ollama אך השרת המקומי לא התחיל להגיב. בדוק אם תהליך אחר משתמש בפורט 11434.";
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            return "לא ניתן להפעיל את Ollama: " + ex.Message;
        }
    }

    private async Task<bool> IsOllamaRespondingAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _probe.GetAsync("http://127.0.0.1:11434/api/tags", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException) { return false; }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested) { return false; }
    }

    private static string? FindOllamaExecutable()
    {
        var candidates = new List<string>();
        var path = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var directory in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            candidates.Add(Path.Combine(directory.Trim(), "ollama.exe"));

        candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs", "Ollama", "ollama.exe"));
        candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "Ollama", "ollama.exe"));

        return candidates.FirstOrDefault(File.Exists);
    }

    public async Task<List<LocalAiEndpointInfo>> DiscoverAvailableEndpointsAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<LocalAiEndpointInfo>();
        foreach (var candidate in Candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var route = candidate.Kind == LocalAiKind.Ollama ? "/api/tags" : "/v1/models";
                using var response = await _probe.GetAsync(candidate.Url + route, cancellationToken);
                if (!response.IsSuccessStatusCode) continue;
                using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
                var models = new List<string>();
                var arrayName = candidate.Kind == LocalAiKind.Ollama ? "models" : "data";
                var idName = candidate.Kind == LocalAiKind.Ollama ? "name" : "id";
                if (doc.RootElement.TryGetProperty(arrayName, out var array) && array.ValueKind == JsonValueKind.Array)
                    foreach (var item in array.EnumerateArray())
                        if (item.TryGetProperty(idName, out var id) && id.ValueKind == JsonValueKind.String &&
                            !string.IsNullOrWhiteSpace(id.GetString())) models.Add(id.GetString()!);
                if (models.Count == 0 && candidate.Kind == LocalAiKind.LlamaServerOpenAi) models.Add("local-model");
                results.Add(new LocalAiEndpointInfo
                {
                    Kind = candidate.Kind, DisplayName = candidate.Name, BaseUrl = candidate.Url,
                    Models = models.Distinct(StringComparer.OrdinalIgnoreCase).ToList()
                });
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
            catch (HttpRequestException) { }
            catch (TaskCanceledException) { }
            catch (JsonException) { }
        }
        return results;
    }

    public async Task<string> AskAsync(LocalAiEndpointInfo endpoint, string model, string userPrompt, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(model)) throw new ArgumentException("יש לבחור מודל מקומי.", nameof(model));
        if (string.IsNullOrWhiteSpace(userPrompt)) throw new ArgumentException("יש להזין שאלה.", nameof(userPrompt));
        var systemPrompt = "אתה Buds Copilot מקומי בעברית עבור Galaxy Buds3 FE. ענה בקצרה. אל תטען שביצעת פעולות, אל תמציא נתוני חומרה ואל תציג שינוי בממשק כהצלחה באוזניות.";
        object payload = endpoint.Kind == LocalAiKind.Ollama
            ? new { model, stream = false, prompt = systemPrompt + "\nשאלת המשתמש: " + userPrompt }
            : new { model, temperature = 0.2, messages = new[] { new { role = "system", content = systemPrompt }, new { role = "user", content = userPrompt } } };
        var route = endpoint.Kind == LocalAiKind.Ollama ? "/api/generate" : "/v1/chat/completions";
        using var body = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        using var response = await _http.PostAsync(endpoint.BaseUrl + route, body, cancellationToken);
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        string? answer = endpoint.Kind == LocalAiKind.Ollama
            ? doc.RootElement.GetProperty("response").GetString()
            : doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
        if (string.IsNullOrWhiteSpace(answer)) throw new InvalidOperationException("שרת ה-AI החזיר תשובה ריקה.");
        return answer.Trim();
    }

    public void Dispose()
    {
        _http.Dispose();
        _probe.Dispose();
        _ollamaProcess?.Dispose(); // Leave the local server running for other applications.
    }
}
