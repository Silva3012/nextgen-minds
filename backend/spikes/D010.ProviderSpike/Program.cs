using System.Globalization;
using System.Text.Json;
using D010.ProviderSpike;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NextGenMinds.Api.Modules.Quests;
using NextGenMinds.Api.Modules.Quests.Validation;

// D-010 provider spike. Usage:
//   dotnet run -- [--dry-run] [--only <name part>] [--requests <id,id>]
// Env: ANTHROPIC_API_KEY, AZURE_OPENAI_ENDPOINT, AZURE_OPENAI_API_KEY. Providers without credentials are skipped.
var dryRun = args.Contains("--dry-run");
var only = ArgValue(args, "--only");
var requestFilter = ArgValue(args, "--requests")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
var baseDir = AppContext.BaseDirectory;
var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);

var services = new ServiceCollection()
    .AddQuestsModule(new ConfigurationBuilder().Build())
    .BuildServiceProvider();
var validator = services.GetRequiredService<IQuestValidator>();
var systemPrompt = QuestPrompt.System(services.GetRequiredService<QuestRuleData>(), services.GetRequiredService<IOptions<QuestRulesOptions>>().Value);
var schema = QuestSchemaForModels.Load(Path.Combine(baseDir, "quest.v1.schema.json"));

var providers = JsonSerializer.Deserialize<ProvidersFile>(File.ReadAllText(Path.Combine(baseDir, "providers.json")), jsonOptions)!.Providers // ! safe: committed file
    .Where(p => only is null || p.Name.Contains(only, StringComparison.OrdinalIgnoreCase))
    .ToList();
var requests = JsonSerializer.Deserialize<List<SpikeRequest>>(File.ReadAllText(Path.Combine(baseDir, "requests.json")), jsonOptions)! // ! safe: committed file
    .Where(r => requestFilter is null || requestFilter.Contains(r.Id))
    .ToList();

using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
var anthropicKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
var azureEndpoint = Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT");
var azureKey = Environment.GetEnvironmentVariable("AZURE_OPENAI_API_KEY");

var runnable = new List<(ProviderConfig Config, IChatProvider Provider)>();
foreach (var p in providers)
{
    IChatProvider? provider = (dryRun, p.Kind) switch
    {
        (true, _) => new FakeProvider(Path.Combine(baseDir, "fixtures")),
        (false, "anthropic") when !string.IsNullOrWhiteSpace(anthropicKey) => new AnthropicProvider(http, p, anthropicKey, schema),
        (false, "azure-openai") when !string.IsNullOrWhiteSpace(azureEndpoint) && !string.IsNullOrWhiteSpace(azureKey)
            => new AzureOpenAiProvider(http, p, new Uri(azureEndpoint.TrimEnd('/') + "/"), azureKey, schema),
        _ => null,
    };
    if (provider is null)
    {
        Console.WriteLine($"Skipping {p.Name}: no credentials for {p.Kind}.");
        continue;
    }

    runnable.Add((p, provider));
}

if (runnable.Count == 0)
{
    Console.WriteLine("Nothing to run. Set ANTHROPIC_API_KEY and/or AZURE_OPENAI_ENDPOINT + AZURE_OPENAI_API_KEY, or use --dry-run.");
    return 1;
}

var runner = new SpikeRunner(validator, systemPrompt);
using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

// Providers run side by side; each provider's requests run one after another (gentle on rate limits).
var perProvider = await Task.WhenAll(runnable.Select(async r =>
{
    var runs = new List<QuestRun>();
    foreach (var request in requests)
    {
        if (cts.IsCancellationRequested)
        {
            break; // Ctrl+C: stop starting new requests, still write the report for what finished
        }

        QuestRun run;
        try
        {
            run = await runner.RunAsync(r.Config, r.Provider, request, cts.Token);
        }
        catch (OperationCanceledException)
        {
            break;
        }

        var note = run.Attempts[^1].Reply.Error is { } error && !run.Passed ? $" ({error})" : string.Empty;
        Console.WriteLine($"{r.Config.Name,-18} {request.Id,-5} {(run.Passed ? "PASS" : "FAIL")} after {run.Attempts.Count} attempt(s), ${run.CostUsd:0.0000}{note}");
        runs.Add(run);
    }

    return runs;
}));

var outDir = Path.Combine(
    Directory.GetCurrentDirectory(),
    "results",
    (dryRun ? "dry-run-" : string.Empty) + DateTime.UtcNow.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture));
ReportWriter.Write(outDir, perProvider.SelectMany(r => r).ToList(), systemPrompt, dryRun);
Console.WriteLine($"Report: {Path.Combine(outDir, "report.md")}");
return 0;

static string? ArgValue(string[] args, string name)
{
    var i = Array.IndexOf(args, name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
}
