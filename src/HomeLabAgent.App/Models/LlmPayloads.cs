using System.Text.Json.Serialization;

namespace HomeLabAgent.App.Models;

public sealed class LlmRequest
{
    [JsonPropertyName("model")]
    public string? Model { get; set; }

    [JsonPropertyName("messages")]
    public List<LlmMessage> Messages { get; } = [];

    [JsonPropertyName("temperature")]
    public double Temperature { get; set; }

    [JsonPropertyName("max_tokens")]
    public int MaxTokens { get; set; }

    [JsonPropertyName("stream")]
    public bool Stream { get; set; }
}

public sealed class LlmMessage
{
    public LlmMessage()
    {
    }

    public LlmMessage(string role, string content)
    {
        Role = role;
        Content = content;
    }

    [JsonPropertyName("role")]
    public string Role { get; set; } = "user";

    [JsonPropertyName("content")]
    public string Content { get; set; } = string.Empty;
}

public sealed class LlmResponse
{
    [JsonPropertyName("output")]
    public string? Output { get; set; }

    [JsonPropertyName("message")]
    public LlmMessage? Message { get; set; }

    [JsonPropertyName("messages")]
    public List<LlmMessage>? Messages { get; set; }

    [JsonPropertyName("choices")]
    public List<LlmChoice>? Choices { get; set; }

    [JsonPropertyName("response")]
    public string? Response { get; set; }

    public string? GetPrimaryText()
    {
        if (!string.IsNullOrWhiteSpace(Output))
        {
            return Output;
        }

        if (!string.IsNullOrWhiteSpace(Response))
        {
            return Response;
        }

        if (!string.IsNullOrWhiteSpace(Message?.Content))
        {
            return Message.Content;
        }

        if (Messages != null)
        {
            string? content = Messages.FirstOrDefault()?.Content;
            if (!string.IsNullOrWhiteSpace(content))
            {
                return content;
            }
        }

        if (Choices != null)
        {
            foreach (LlmChoice choice in Choices)
            {
                if (!string.IsNullOrWhiteSpace(choice.Message?.Content))
                {
                    return choice.Message.Content;
                }

                if (!string.IsNullOrWhiteSpace(choice.Text))
                {
                    return choice.Text;
                }
            }
        }

        return null;
    }
}

public sealed class LlmChoice
{
    [JsonPropertyName("message")]
    public LlmMessage? Message { get; set; }

    [JsonPropertyName("text")]
    public string? Text { get; set; }
}
