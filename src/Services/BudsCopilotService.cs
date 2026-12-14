using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace GalaxyBudsStudio.Services;

/// <summary>
/// Local-only Buds Copilot. Tries a locally running Ollama instance first,
/// then falls back to transparent deterministic guidance. No cloud endpoint is used.
/// </summary>
public sealed class BudsCopilotService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(25) };
    private const string OllamaTags = "http://127.0.0.1:11434/api/tags";
    private const string OllamaGenerate = "http://127.0.0.1:11434/api/generate";

    public async Task<(string Engine, string Reply)> AskAsync(string prompt, string diagnostics, CancellationToken cancellationToken = default)
    {
        var question = (prompt ?? string.Empty).Trim();
        if (question.Length == 0) return ("Buds Neural-Lite (Offline)", "כתוב שאלה כדי להתחיל.");

        try
        {
            using var tagsResponse = await Http.GetAsync(OllamaTags, cancellationToken);
            tagsResponse.EnsureSuccessStatusCode();
            using var tagsJson = JsonDocument.Parse(await tagsResponse.Content.ReadAsStringAsync(cancellationToken));
            var models = tagsJson.RootElement.GetProperty("models");
            if (models.GetArrayLength() > 0)
            {
                var model = models[0].GetProperty("name").GetString();
                if (!string.IsNullOrWhiteSpace(model))
                {
                    var payload = JsonSerializer.Serialize(new
                    {
                        model,
                        stream = false,
                        prompt = "אתה Buds Copilot מקומי בעברית. ענה בקצרה ועל בסיס הנתונים בלבד. אל תטען שביצעת פעולות. אל תמציא אחוזי סוללה או יכולות חומרה.\nאבחון תוכנה: " + diagnostics + "\nשאלת המשתמש: " + question
                    });
                    using var body = new StringContent(payload, Encoding.UTF8, "application/json");
                    using var response = await Http.PostAsync(OllamaGenerate, body, cancellationToken);
                    response.EnsureSuccessStatusCode();
                    using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
                    var answer = json.RootElement.TryGetProperty("response", out var value) ? value.GetString()?.Trim() : null;
                    if (!string.IsNullOrWhiteSpace(answer)) return ($"Ollama מקומי ({model})", answer);
                }
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException)
        {
            // Local model is optional. A deterministic offline fallback remains available.
        }

        return ("Buds Neural-Lite (Offline)", RuleReply(question, diagnostics));
    }

    private static string RuleReply(string q, string diagnostics)
    {
        if (ContainsAny(q, "סטטוס", "מצב", "בדיקה", "סרוק"))
            return "זהו סיכום אבחון התוכנה הזמין כרגע:\n" + diagnostics +
                   "\nהמידע מתייחס למחשב ולחיבור התוכנה בלבד; הוא אינו מאמת את מצב הסוללה או פעולת האוזניות.";
        if (ContainsAny(q, "סוללה", "ANC", "מגע", "אקולייזר", "EQ"))
            return "בגרסה הנוכחית אין אימות מלא לחלק מהנתונים והפקודות של Buds3 FE. אציג נתוני סוללה רק לאחר קבלה ופענוח מאומתים; בחירת מצב בממשק אינה הוכחה שהאוזניות ביצעו אותו.";
        if (ContainsAny(q, "לא מתחבר", "תקלה", "בעיה", "לא עובד"))
            return "אפשר להתחיל ברענון רשימת Bluetooth, לוודא שהאוזניות מצומדות ב-Windows ולנסות חיבור מחדש. לא בוצע שינוי במחשב בעקבות ההודעה הזאת.";
        if (ContainsAny(q, "פרופיל", "הגדרות"))
            return "פרופילים והעדפות נשמרים במחשב. אין כרגע הוכחה שההגדרות נכתבות לזיכרון האוזניות או נשמרות בעת מעבר למכשיר אחר.";
        return "אני פועל במצב אופליין בסיסי. אפשר לשאול על מצב Bluetooth, אבחון, פרופילים או מגבלות Buds3 FE. להתכתבות חופשית יותר אפשר להתקין ולהפעיל Ollama ומודל שפה מקומי; אין חיבור לשירות AI בענן.";
    }

    private static bool ContainsAny(string text, params string[] terms) =>
        terms.Any(term => text.Contains(term, StringComparison.OrdinalIgnoreCase));
}
