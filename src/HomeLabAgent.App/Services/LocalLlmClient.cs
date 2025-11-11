using System.IO;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using HomeLabAgent.App.Configuration;
using HomeLabAgent.App.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HomeLabAgent.App.Services;

public sealed class LocalLlmClient : ILlmClient
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;
    private readonly IOptions<LlmOptions> _options;
    private readonly ILogger<LocalLlmClient> _logger;

    public LocalLlmClient(HttpClient httpClient, IOptions<LlmOptions> options, ILogger<LocalLlmClient> logger)
    {
        _httpClient = httpClient;
        _options = options;
        _logger = logger;
    }

    public async Task<string?> GetResponseAsync(string userMessage, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userMessage))
        {
            throw new ArgumentException("User message cannot be empty.", nameof(userMessage));
        }

        LlmOptions options = _options.Value;

        LlmRequest request = new()
        {
            Model = options.Model,
            Temperature = options.Temperature,
            MaxTokens = options.MaxTokens,
            Stream = false
        };

        if (!string.IsNullOrWhiteSpace(options.SystemPrompt))
        {
            request.Messages.Add(new LlmMessage("system", options.SystemPrompt));
        }

        request.Messages.Add(new LlmMessage("user", userMessage));

        using HttpRequestMessage httpRequest = new(HttpMethod.Post, BuildEndpoint(options))
        {
            Content = new StringContent(JsonSerializer.Serialize(request, SerializerOptions), Encoding.UTF8, "application/json")
        };

        ApplyApiKey(httpRequest, options);

        using HttpResponseMessage response = await _httpClient.SendAsync(httpRequest, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            string errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogWarning("LLM endpoint returned {StatusCode}. Body: {Body}", response.StatusCode, Truncate(errorBody, 500));
            return null;
        }

        await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        LlmResponse? payload = await JsonSerializer.DeserializeAsync<LlmResponse>(stream, SerializerOptions, cancellationToken);

        return payload?.GetPrimaryText();
    }

    private static string BuildEndpoint(LlmOptions options)
    {
        string endpoint = string.IsNullOrWhiteSpace(options.EndpointPath)
            ? "/v1/chat/completions"
            : options.EndpointPath;

        if (!endpoint.StartsWith('/'))
        {
            endpoint = "/" + endpoint;
        }

        return endpoint;
    }

    private static void ApplyApiKey(HttpRequestMessage request, LlmOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(options.ApiKeyHeaderName) || options.ApiKeyHeaderName.Equals("Authorization", StringComparison.OrdinalIgnoreCase))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
            return;
        }

        request.Headers.TryAddWithoutValidation(options.ApiKeyHeaderName, options.ApiKey);
    }

    private static string Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
        {
            return value ?? string.Empty;
        }

        return value[..maxLength] + "...";
    }
}
