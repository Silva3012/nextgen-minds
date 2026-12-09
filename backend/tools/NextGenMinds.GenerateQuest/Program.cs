using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NextGenMinds.Api.Modules.Quests;
using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Shared.Ai;
using NextGenMinds.GenerateQuest;

var (request, error) = CliArguments.Parse(args);
if (request is null)
{
    await Console.Error.WriteLineAsync($"{error}{Environment.NewLine}{CliArguments.Usage}");
    return 2;
}

// Key from user-secrets or the Ai__Anthropic__ApiKey environment variable. Never from a committed file.
var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: true)
    .AddUserSecrets<CollectingAiCallLogger>()
    .AddEnvironmentVariables()
    .Build();

var calls = new CollectingAiCallLogger();
var services = new ServiceCollection();
services.AddLogging(logging => logging.AddConsole().SetMinimumLevel(LogLevel.Warning));
services.AddSingleton<IAiCallLogger>(calls);
services.AddAnthropicAi(configuration);
services.AddQuestsModule(configuration);

await using var provider = services.BuildServiceProvider();
using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancellation.Cancel();
};

var result = await provider.GetRequiredService<IQuestGenerationPipeline>().GenerateAsync(request, cancellation.Token);

if (result.IsSuccess)
{
    Console.WriteLine(QuestPrinter.ToJson(result.Value));
}
else
{
    Console.WriteLine($"No Quest: {result.Error.Code}. {result.Error.Message}");
    foreach (var reason in result.Error.Reasons)
    {
        Console.WriteLine($"  - {reason}");
    }
}

Console.WriteLine();
Console.WriteLine(CallTable.Render(calls.Calls));

if (calls.Calls.Any(call => call.Outcome == AiCallOutcomes.NotConfigured))
{
    await Console.Error.WriteLineAsync("No API key found. Run: dotnet user-secrets set \"Ai:Anthropic:ApiKey\" \"<key>\" --project backend/tools/NextGenMinds.GenerateQuest");
}

return result.IsSuccess ? 0 : 1;
