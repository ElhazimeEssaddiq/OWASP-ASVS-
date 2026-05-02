using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SecurityNorms.Services;

public class GeminiChatService
{
    private readonly HttpClient _http;
    private readonly ILogger<GeminiChatService> _logger;
    private readonly string _apiKey;
    private readonly string _model;

    private const string SystemPrompt = @"You are an expert security audit assistant for the ASVS Security Auditor application.
Your role is to help auditors understand and apply security norms and standards including:
- OWASP ASVS (Application Security Verification Standard)
- ISO/IEC 27001 and ISO/IEC 27002
- NIST Cybersecurity Framework (CSF) and NIST SP 800-53
- GDPR, PCI-DSS, SOC 2
- CIS Controls

Guidelines:
- Provide clear, concise, and accurate answers grounded in recognized security standards.
- When relevant, cite the specific control or section (e.g., 'ASVS V2.1.1', 'ISO 27001 A.9.2.3').
- If a question is ambiguous, ask a clarifying question.
- For audit checklist items, explain what to verify, why it matters, and common evidence to collect.
- If asked about something outside security/audit/compliance, politely steer back to the topic.
- Respond in the language the user writes in (English, French, etc.).
- Keep answers practical and actionable for auditors in the field.";

    public GeminiChatService(HttpClient http, IConfiguration config, ILogger<GeminiChatService> logger)
    {
        _http = http;
        _logger = logger;
        _apiKey = config["Gemini:ApiKey"] ?? throw new InvalidOperationException("Gemini:ApiKey not configured");
        _model = config["Gemini:Model"] ?? "gemini-1.5-flash";
    }

    public async Task<string> AskAsync(string userMessage, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(userMessage))
            return "Please type a question.";

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent";

        var payload = new GeminiRequest
        {
            SystemInstruction = new Content
            {
                Parts = new[] { new Part { Text = SystemPrompt } }
            },
            Contents = new[]
            {
                new Content
                {
                    Role = "user",
                    Parts = new[] { new Part { Text = userMessage } }
                }
            },
            GenerationConfig = new GenerationConfig
            {
                Temperature = 0.4,
                MaxOutputTokens = 1024
            }
        };

        var json = JsonSerializer.Serialize(payload);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = content };
        request.Headers.Add("x-goog-api-key", _apiKey);

        try
        {
            using var resp = await _http.SendAsync(request, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);

            if (!resp.IsSuccessStatusCode)
            {
                _logger.LogError("Gemini API error {Status}: {Body}", resp.StatusCode, body);
                return "Sorry, the assistant is unavailable right now. Please try again.";
            }

            using var doc = JsonDocument.Parse(body);
            var text = doc.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();

            return text ?? "No response.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Gemini call failed");
            return "An error occurred while contacting the assistant.";
        }
    }

    private class GeminiRequest
    {
        [JsonPropertyName("system_instruction")]
        public Content? SystemInstruction { get; set; }

        [JsonPropertyName("contents")]
        public Content[] Contents { get; set; } = Array.Empty<Content>();

        [JsonPropertyName("generationConfig")]
        public GenerationConfig? GenerationConfig { get; set; }
    }

    private class Content
    {
        [JsonPropertyName("role")]
        public string? Role { get; set; }

        [JsonPropertyName("parts")]
        public Part[] Parts { get; set; } = Array.Empty<Part>();
    }

    private class Part
    {
        [JsonPropertyName("text")]
        public string Text { get; set; } = "";
    }

    private class GenerationConfig
    {
        [JsonPropertyName("temperature")]
        public double Temperature { get; set; }

        [JsonPropertyName("maxOutputTokens")]
        public int MaxOutputTokens { get; set; }
    }
}
