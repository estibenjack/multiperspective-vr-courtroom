using System.Text.Json;

// SPIKE: throwaway client to test if gemini's structured output is reliable enough to build on.
// sends one question, reports what came back.
// judging the reply (parse, schema, retries) is deliberately left to the caller.
public class GeminiWitnessClient
{
    // readonly = fields can only be assigned here or in constructor
    private readonly HttpClient httpClient;
    private readonly string apiKey;
    private readonly string model;
    private const string witnessPrompt = "You are a witness in a courtroom trial. Stay in character. Answer only from what you personally saw.";

    public GeminiWitnessClient(
        HttpClient httpClient,
        IConfiguration configuration)
    {
        this.httpClient = httpClient;
        // reads key from configuration (supplied locally by user-secrets)
        apiKey = configuration["Gemini:ApiKey"]
            ?? throw new InvalidOperationException("Gemini API key is missing.");
        // model name is in appsettings.json
        model = configuration["Gemini:Model"]
            ?? throw new InvalidOperationException("Gemini model is missing.");
    }

    private static object BuildBody(string question)
    {
        return new
        {
            systemInstruction = new
            {
                parts = new[] { new { text = witnessPrompt } }
            },
            contents = new[]
            {
                new{role = "user", parts = new[] { new {text=question}}}
            },
            generationConfig = new
            {
                temperature = 0.7,
                responseMimeType = "application/json",
                // responseSchema determines the shape of the reply
                responseSchema = new
                {
                    type = "OBJECT",
                    properties = new
                    {
                        speech = new { type = "STRING" },
                        intent = new
                        {
                            type = "STRING",
                            @enum = new[] { "answer", "deflect", "refuse", "clarify" }
                        },
                        // facts_used is a trace for testing (only speech will be made public)
                        facts_used = new
                        {
                            type = "ARRAY",
                            items = new { type = "STRING" }
                        }
                    },
                    required = new[] { "speech", "intent", "facts_used" }
                }
            }
        };
    }

    private HttpRequestMessage BuildRequest(object body)
    {
        var url = "https://generativelanguage.googleapis.com/v1beta/models/" + $"{Uri.EscapeDataString(model)}:generateContent";

        var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("x-goog-api-key", apiKey);
        request.Content = JsonContent.Create(body);

        return request;
    }

    // returns null if nothing usable found
    private static string? ExtractText(JsonElement root)
    {
        if (!root.TryGetProperty("candidates", out var candidates)
            || candidates.GetArrayLength() == 0
            || !candidates[0].TryGetProperty("content", out var content)
            || !content.TryGetProperty("parts", out var parts))
        {
            return null;
        }

        var texts = new List<string>();

        foreach (var part in parts.EnumerateArray())
        {
            // skip it if it's a thought
            if (part.TryGetProperty("thought", out var thought)
                && thought.ValueKind == JsonValueKind.True)
            {
                continue;
            }
            // if it has "text", read it as a string
            if (part.TryGetProperty("text", out var text))
            {
                var value = text.GetString();

                // if the string isn't blank, add it to texts
                if (!string.IsNullOrWhiteSpace(value))
                {
                    texts.Add(value);
                }
            }
        }

        // if texts is empty -> return null
        // otherwise return the texts joined together
        if (texts.Count == 0)
        {
            return null;
        }
        return String.Join('\n', texts);
    }

    // returns null if nothing usable found
    private static string? ExtractFinishReason(JsonElement root)
    {
        if (!root.TryGetProperty("candidates", out var candidates)
            || candidates.GetArrayLength() == 0
            || !candidates[0].TryGetProperty("finishReason", out var finishReason))
        {
            return null;
        }
        return finishReason.GetString();
    }

    // Task<string> represents asynchronous operation returning a string
    // optional token lets caller cancel operation
    public async Task<string> GetAnswerAsync(
        string question,
        CancellationToken cancellationToken = default)
    {
        var body = BuildBody(question);

        using var request = BuildRequest(body);

        using var response = await httpClient.SendAsync(
            request,
            cancellationToken);

        // var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
        // Console.WriteLine($"{(int)response.StatusCode}: {errorBody}");

        // throw HttpRequestException for an unsuccessful HTTP status
        // program.cs handles this and returns a controlled error response
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(cancellationToken);

        // Console.WriteLine(json);

        using var document = JsonDocument.Parse(json);

        var text = ExtractText(document.RootElement);

        if (text is null)
        {
            throw new InvalidOperationException("Gemini returned no text answer.");
        }

        return text;
    }

    // returns what happened instead of throwing on a bad HTTP status
    // network failures can still throw, so the harness has to catch them
    public async Task<RawResult> GetRawStructuredAsync(string question, CancellationToken cancellationToken = default)
    {
        var body = BuildBody(question);

        using var request = BuildRequest(body);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        var json = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
            return new RawResult(null, null, (int)response.StatusCode, json);

        using var doc = JsonDocument.Parse(json);
        var text = ExtractText(doc.RootElement);
        var finish = ExtractFinishReason(doc.RootElement);

        return new RawResult(text, finish, (int)response.StatusCode, null);
    }
}

public record RawResult(string? Text, string? FinishReason, int HttpStatus, string? ErrorBody);