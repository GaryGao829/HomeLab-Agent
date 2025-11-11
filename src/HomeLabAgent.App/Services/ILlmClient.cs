namespace HomeLabAgent.App.Services;

public interface ILlmClient
{
    Task<string?> GetResponseAsync(string userMessage, CancellationToken cancellationToken);
}
