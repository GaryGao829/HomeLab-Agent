using System.ComponentModel.DataAnnotations;

namespace HomeLabAgent.App.Configuration;

public sealed class LlmOptions
{
    public const string SectionName = "Llm";

    [Required]
    public string BaseUrl { get; set; } = "http://localhost:11434";

    public string EndpointPath { get; set; } = "/v1/chat/completions";

    [Required]
    public string Model { get; set; } = "local-model";

    public string? SystemPrompt { get; set; } = "You are the HomeLab agent. Keep responses short and actionable.";

    public string? ApiKey { get; set; }

    public string ApiKeyHeaderName { get; set; } = "Authorization";

    [Range(0, 2)]
    public double Temperature { get; set; } = 0.3;

    [Range(32, 8192)]
    public int MaxTokens { get; set; } = 512;

    [Range(5, 600)]
    public int TimeoutSeconds { get; set; } = 60;

    public string? WelcomeMessage { get; set; }
}
