using HomeLabAgent.App.Configuration;
using HomeLabAgent.App.Services;
using Microsoft.Agents.Builder;
using Microsoft.Agents.Builder.App;
using Microsoft.Agents.Builder.State;
using Microsoft.Agents.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HomeLabAgent.App.Agents;

public sealed class HomeLabAgentApplication : AgentApplication
{
    private readonly ILlmClient _llmClient;
    private readonly ILogger<HomeLabAgentApplication> _logger;
    private readonly LlmOptions _llmOptions;

    public HomeLabAgentApplication(
        AgentApplicationOptions options,
        ILlmClient llmClient,
        IOptions<LlmOptions> llmOptions,
        ILogger<HomeLabAgentApplication> logger) : base(options)
    {
        _llmClient = llmClient;
        _logger = logger;
        _llmOptions = llmOptions.Value;

        OnConversationUpdate(ConversationUpdateEvents.MembersAdded, WelcomeMessageAsync);
        OnActivity(ActivityTypes.Message, HandleMessageAsync);
    }

    private async Task WelcomeMessageAsync(ITurnContext turnContext, ITurnState turnState, CancellationToken cancellationToken)
    {
        foreach (ChannelAccount member in turnContext.Activity.MembersAdded)
        {
            if (member.Id == turnContext.Activity.Recipient.Id)
            {
                continue;
            }

            string welcomeMessage = string.IsNullOrWhiteSpace(_llmOptions.WelcomeMessage)
                ? "Welcome to the HomeLab Agent. Ask me Anything about your environment."
                : _llmOptions.WelcomeMessage;

            await turnContext.SendActivityAsync(MessageFactory.Text(welcomeMessage), cancellationToken);
        }
    }

    private async Task HandleMessageAsync(ITurnContext turnContext, ITurnState turnState, CancellationToken cancellationToken)
    {
        string? userText = turnContext.Activity.Text?.Trim();

        if (string.IsNullOrWhiteSpace(userText))
        {
            await turnContext.SendActivityAsync("I did not receive a message to route to the model. Try again with some text.", cancellationToken: cancellationToken);
            return;
        }

        try
        {
            string? response = await _llmClient.GetResponseAsync(userText, cancellationToken);

            if (string.IsNullOrWhiteSpace(response))
            {
                await turnContext.SendActivityAsync(
                    "The local language model did not return a response. Make sure it is running and reachable.",
                    cancellationToken: cancellationToken);
                return;
            }

            await turnContext.SendActivityAsync(response, cancellationToken: cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to call the local LLM endpoint.");
            await turnContext.SendActivityAsync(
                "I could not reach the local model. Check the agent logs for details and try again.",
                cancellationToken: cancellationToken);
        }
    }
}
