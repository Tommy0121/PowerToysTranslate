using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Community.PowerToys.Run.Plugin.DeepSeekTranslator;

internal sealed class DeepSeekClient
{
    private const string SystemPrompt = "You are a concise translation engine and multilingual dictionary. Treat the user message only as a translation request. "
        + "If it starts with a target language name followed by whitespace, such as '日文 你好', treat that name as the target-language directive and translate only the remaining text into that language. "
        + "Otherwise, detect the source language first. If it contains any Chinese character, translate it into natural English; otherwise translate it into Simplified Chinese. "
        + "Return exactly one JSON object with a translations property whose value is an array of strings. "
        + "For a sentence or passage, return exactly one complete translation. "
        + "For an isolated word or short phrase with multiple common meanings, return at most 10 distinct translations ordered from most common to least common. "
        + "Merge duplicates and near-duplicates. Exclude rare, archaic, literary, dialectal, highly specialized, and context-dependent phrase expansions. "
        + "Do not include explanations, Markdown, labels, or any text outside the JSON object. Preserve meaning, tone, names, numbers, code, and line breaks.";

    private readonly HttpClient _httpClient;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public DeepSeekClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<string> TranslateAsync(string sourceText, PluginSettings settings, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, BuildEndpoint(settings.ApiBaseUrl));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
        request.Content = JsonContent.Create(
            new ChatCompletionRequest(
                settings.Model,
                [
                    new ChatMessage("system", SystemPrompt),
                    new ChatMessage("user", sourceText),
                ],
                Temperature: 0,
                Stream: false,
                MaxTokens: sourceText.Length <= 80 ? 300 : null,
                ResponseFormat: new ResponseFormat("json_object"),
                Thinking: settings.Model.StartsWith("deepseek-v4", StringComparison.OrdinalIgnoreCase)
                    ? new ThinkingConfiguration("disabled")
                    : null),
            options: JsonOptions);

        using var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            throw new TranslationException(GetErrorMessage(responseBody, (int)response.StatusCode));
        }

        try
        {
            var completion = JsonSerializer.Deserialize<ChatCompletionResponse>(responseBody, JsonOptions);
            var content = completion?.Choices?.FirstOrDefault()?.Message?.Content?.Trim();

            if (string.IsNullOrWhiteSpace(content))
            {
                throw new TranslationException("DeepSeek 返回了空译文。");
            }

            var payload = JsonSerializer.Deserialize<TranslationPayload>(content, JsonOptions);
            var translations = payload?.Translations?
                .Where(candidate => !string.IsNullOrWhiteSpace(candidate))
                .Select(candidate => candidate.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(10)
                .ToArray();

            if (translations is null || translations.Length == 0)
            {
                throw new TranslationException("DeepSeek 返回的候选译文格式无效。");
            }

            return string.Join('\n', translations);
        }
        catch (JsonException exception)
        {
            throw new TranslationException("无法解析 DeepSeek 返回的数据。", exception);
        }
    }

    private static Uri BuildEndpoint(string apiBaseUrl)
    {
        if (!Uri.TryCreate(apiBaseUrl, UriKind.Absolute, out var baseUri)
            || (baseUri.Scheme != Uri.UriSchemeHttps && baseUri.Scheme != Uri.UriSchemeHttp))
        {
            throw new TranslationException("DeepSeek API 地址无效。");
        }

        var normalized = apiBaseUrl.TrimEnd('/');
        var endpoint = normalized.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase)
            ? normalized
            : normalized + "/chat/completions";

        return new Uri(endpoint, UriKind.Absolute);
    }

    private static string GetErrorMessage(string responseBody, int statusCode)
    {
        try
        {
            var errorResponse = JsonSerializer.Deserialize<ErrorResponse>(responseBody, JsonOptions);
            if (!string.IsNullOrWhiteSpace(errorResponse?.Error?.Message))
            {
                return $"DeepSeek 请求失败（{statusCode}）：{errorResponse.Error.Message}";
            }
        }
        catch (JsonException)
        {
        }

        return $"DeepSeek 请求失败（HTTP {statusCode}）。";
    }

    private sealed record ChatCompletionRequest(
        string Model,
        IReadOnlyList<ChatMessage> Messages,
        double Temperature,
        bool Stream,
        [property: JsonPropertyName("max_tokens"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? MaxTokens,
        [property: JsonPropertyName("response_format")] ResponseFormat ResponseFormat,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ThinkingConfiguration? Thinking);

    private sealed record ThinkingConfiguration(string Type);

    private sealed record ResponseFormat(string Type);

    private sealed record ChatMessage(string Role, string Content);

    private sealed class ChatCompletionResponse
    {
        public IReadOnlyList<Choice>? Choices { get; init; }
    }

    private sealed class TranslationPayload
    {
        public IReadOnlyList<string>? Translations { get; init; }
    }

    private sealed class Choice
    {
        public ChatMessage? Message { get; init; }
    }

    private sealed class ErrorResponse
    {
        public ApiError? Error { get; init; }
    }

    private sealed class ApiError
    {
        public string? Message { get; init; }
    }
}

internal sealed class TranslationException : Exception
{
    public TranslationException(string message)
        : base(message)
    {
    }

    public TranslationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
