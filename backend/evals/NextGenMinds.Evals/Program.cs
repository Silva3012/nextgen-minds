using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NextGenMinds.Api.Modules.Quests;
using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Shared.Ai;
using NextGenMinds.Api.Shared.Ai.Anthropic;
using NextGenMinds.Evals;

if (args.Length > 0 && args[0] == ExportRatingsArguments.CommandName)
{
    var export = ExportRatingsArguments.Parse(args[1..], Environment.GetEnvironmentVariable(ExportRatingsArguments.ConnectionVariable));
    if (export.IsFailure)
    {
        await Console.Error.WriteLineAsync($"{export.Error}{Environment.NewLine}{ExportRatingsArguments.Usage}");
        return 2;
    }

    using var exportCancellation = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        exportCancellation.Cancel();
    };

    var outPath = export.Value.OutPath
        ?? Path.Combine(EvalPaths.FindEvalsRoot(Directory.GetCurrentDirectory()), "quest-set", "ratings-pilot.csv");
    return await new ExportRatingsCommand(new PostgresPilotRatingSource(export.Value.Connection), Console.Out, Console.Error)
        .ExecuteAsync(outPath, exportCancellation.Token);
}

var parsed = EvalArguments.Parse(args);
if (parsed.IsFailure)
{
    await Console.Error.WriteLineAsync($"{parsed.Error}{Environment.NewLine}{EvalArguments.Usage}");
    return 2;
}

var options = parsed.Value;
using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancellation.Cancel();
};

if (options.RatingsPath is not null)
{
    return await new RatingsCommand(Console.Out, Console.Error).ExecuteAsync(options.RatingsPath, cancellation.Token);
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

// Wrap the safety reviewer so the report can show the Quest an unsafe verdict was about (registered last, so it wins).
services.AddSingleton<AnthropicSafetyReviewer>();
services.AddSingleton<CapturingSafetyReviewer>(sp => new CapturingSafetyReviewer(
    sp.GetRequiredService<AnthropicSafetyReviewer>(),
    sp.GetRequiredService<IQuestValidator>()));
services.AddSingleton<ISafetyReviewer>(sp => sp.GetRequiredService<CapturingSafetyReviewer>());
services.AddQuestsModule(configuration);

await using var provider = services.BuildServiceProvider();
var ai = provider.GetRequiredService<IOptions<AnthropicOptions>>().Value;
var evalsRoot = EvalPaths.FindEvalsRoot(Directory.GetCurrentDirectory());
var settings = new EvalSettings(
    ai.Model,
    !string.IsNullOrWhiteSpace(ai.ApiKey),
    CostEstimator.PerRequestUsd(ai),
    Path.Combine(evalsRoot, "quest-set", "requests.json"),
    Path.Combine(evalsRoot, "reports"));

var runner = new EvalRunner(provider.GetRequiredService<IQuestGenerationPipeline>(), calls, provider.GetRequiredService<CapturingSafetyReviewer>());
return await new GenerationCommand(runner, settings, TimeProvider.System, Console.Out, Console.Error)
    .ExecuteAsync(options, cancellation.Token);
