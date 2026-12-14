using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;

namespace NextGenMinds.IntegrationTests.Portfolio;

/// <summary>
/// The Azure Storage emulator in a generic Testcontainers container (decision: no Testcontainers.Azurite package).
/// Only the Blob service runs.
/// </summary>
internal sealed class AzuriteFixture
{
    private const int _blobPort = 10000;

    // Azurite's public development account and key. They are documented by Microsoft and only work against the emulator.
    private const string _account = "devstoreaccount1";
    private const string _key = "Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==";

    private readonly IContainer _container = new ContainerBuilder("mcr.microsoft.com/azure-storage/azurite:3.38.0")
        .WithPortBinding(_blobPort, assignRandomHostPort: true)
        .WithCommand("azurite-blob", "--blobHost", "0.0.0.0")
        .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(_blobPort))
        .Build();

    public string ConnectionString =>
        $"DefaultEndpointsProtocol=http;AccountName={_account};AccountKey={_key};" +
        $"BlobEndpoint=http://{_container.Hostname}:{_container.GetMappedPublicPort(_blobPort)}/{_account};";

    public Task InitializeAsync() => _container.StartAsync();

    public async Task DisposeAsync() => await _container.DisposeAsync();
}
