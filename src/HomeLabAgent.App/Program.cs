using HomeLabAgent.App.Agents;
using HomeLabAgent.App.Configuration;
using HomeLabAgent.App.Services;
using Microsoft.Agents.Builder;
using Microsoft.Agents.Hosting.AspNetCore;
using Microsoft.Agents.Storage;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.AddAgentApplicationOptions();

builder.Services.AddOptions<LlmOptions>()
    .Bind(builder.Configuration.GetSection(LlmOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddHttpClient<ILlmClient, LocalLlmClient>((sp, client) =>
{
    var options = sp.GetRequiredService<IOptions<LlmOptions>>().Value;

    if (!Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri))
    {
        throw new InvalidOperationException($"Invalid Llm:BaseUrl value '{options.BaseUrl}'. Provide an absolute URI.");
    }

    client.BaseAddress = baseUri;
    client.Timeout = TimeSpan.FromSeconds(Math.Clamp(options.TimeoutSeconds, 5, 600));
});

builder.Services.AddSingleton<IStorage, MemoryStorage>();
builder.Services.AddControllers();

builder.AddAgent<HomeLabAgentApplication>();

var app = builder.Build();

app.MapGet("/", () => "HomeLab Agent is running.");

app.MapPost("/api/messages", async (HttpRequest request, HttpResponse response, IAgentHttpAdapter adapter, IAgent agent, CancellationToken cancellationToken) =>
{
    await adapter.ProcessAsync(request, response, agent, cancellationToken);
});

var serverSection = app.Configuration.GetSection("Server");
if (serverSection.GetValue<bool>("ExposeDevEndpoint", true))
{
    var devPort = serverSection.GetValue("Port", 3978);
    app.Urls.Add($"http://localhost:{devPort}");
}

app.Run();
