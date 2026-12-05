using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6;
using StudioWhy.Terraform.Plugin.Test.Services;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test;

/// <summary>
/// Hands one recording logger to every category, so a test reads what the code under test logged.
/// </summary>
internal sealed class RecordingLoggerProvider : ILoggerProvider
{
    private readonly RecordingLogger _logger;

    public RecordingLoggerProvider(RecordingLogger logger)
    {
        _logger = logger;
    }

    public ILogger CreateLogger(string categoryName) => _logger;

    public void Dispose()
    {
    }
}

[TestFixture(Category = TestCategory.Unit)]
internal class Startup_Tests
{
    private const string ProviderName = "example.com/example/dotnetsample";
    private const string DevelopmentEnvironment = "Development";
    private const string RootPath = "/";
    private const string UnknownPath = "/nothing-here";
    private const int ServerPort = 5344;
    private const string RootMessageStart = "Communication with gRPC endpoints must be made through a gRPC client.";

    private Startup _startup;
    private ServiceCollection _services;
    private FakeHostApplicationLifetime _lifetime;
    private FakeServerAddressesFeature _addresses;
    private FeatureCollection _features;
    private TerraformPluginHostOptions _options;
    private FakeWebHostEnvironment _environment;
    private RecordingLogger _logger;

    [SetUp]
    public void SetUp()
    {
        _startup = new Startup();
        _services = new ServiceCollection();
        _logger = new RecordingLogger();
        _services.AddLogging();
        DiagnosticListener diagnosticListener = new DiagnosticListener("Startup_Tests");
        _services.AddSingleton(diagnosticListener);
        _services.AddSingleton<DiagnosticSource>(diagnosticListener);
        _services.AddSingleton<ILoggerProvider>(new RecordingLoggerProvider(_logger));
        _lifetime = new FakeHostApplicationLifetime();
        _addresses = new FakeServerAddressesFeature();
        _addresses.Addresses.Add($"http://localhost:{ServerPort}");
        _features = new FeatureCollection();
        _features.Set<IServerAddressesFeature>(_addresses);
        _options = new TerraformPluginHostOptions { FullProviderName = ProviderName, DebugMode = true };
        _environment = new FakeWebHostEnvironment();
        _services.AddSingleton<IWebHostEnvironment>(_environment);
    }

    private static async Task<(int StatusCode, string Body)> GetAsync(RequestDelegate pipeline, IServiceProvider services, string path)
    {
        using MemoryStream body = new MemoryStream();
        DefaultHttpContext context = new DefaultHttpContext { RequestServices = services };
        context.Request.Method = HttpMethods.Get;
        context.Request.Path = path;
        context.Response.Body = body;

        await pipeline(context);

        return (context.Response.StatusCode, Encoding.UTF8.GetString(body.ToArray()));
    }

    private RequestDelegate Configure(out ServiceProvider provider)
    {
        _startup.ConfigureServices(_services);
        _services.AddSingleton<IResourceProvider<ProtocolTestObject>, FakeProviderBackend>();
        provider = _services.BuildServiceProvider();
        ApplicationBuilder app = new ApplicationBuilder(provider, _features);
        _startup.Configure(app, _lifetime, _environment, provider.GetRequiredService<ILoggerFactory>(), Options.Create(_options));
        return app.Build();
    }

    [Test]
    public void ConfigureServices_RegistersTheCoreServicesOfThePlugin()
    {
        _startup.ConfigureServices(_services);
        _services.AddSingleton<IResourceProvider<ProtocolTestObject>, FakeProviderBackend>();
        ServiceProvider provider = _services.BuildServiceProvider();

        Assert.That(provider.GetRequiredService<ResourceProviderHost<ProtocolTestObject>>(), Is.Not.Null);
    }

    [Test]
    public async Task Configure_AnswersTheRootPathWithAnExplanationOfHowToTalkToGrpc()
    {
        RequestDelegate pipeline = Configure(out ServiceProvider provider);

        (int statusCode, string body) = await GetAsync(pipeline, provider, RootPath);

        Assert.That(statusCode, Is.EqualTo(StatusCodes.Status200OK));
        Assert.That(body, Does.StartWith(RootMessageStart));
    }

    [Test]
    public async Task Configure_AnswersAnUnknownPathWithNotFound()
    {
        RequestDelegate pipeline = Configure(out ServiceProvider provider);

        (int statusCode, string body) = await GetAsync(pipeline, provider, UnknownPath);

        Assert.That(statusCode, Is.EqualTo(StatusCodes.Status404NotFound));
        Assert.That(body, Is.Empty);
    }

    [Test]
    public void Configure_MapsTheTfplugin6GrpcMethodsAsEndpoints()
    {
        Configure(out ServiceProvider provider);

        // Configure builds the endpoints lazily, so the data sources are read from the routing services after the pipeline was built.
        string[] names = provider.GetServices<EndpointDataSource>().SelectMany(source => source.Endpoints).Select(endpoint => endpoint.DisplayName).ToArray();

        Assert.That(names, Has.Some.EndsWith("/tfplugin6.Provider/GetProviderSchema"));
        Assert.That(names, Has.Some.EndsWith("/tfplugin6.Provider/ApplyResourceChange"));
    }

    [Test]
    public void Configure_PrintsTheHandshakeWhenTheApplicationStarts()
    {
        Configure(out ServiceProvider provider);
        Assert.That(_logger.Messages, Is.Empty);

        _lifetime.NotifyStarted();

        // In debug mode the handshake is the reattach hint, which goes to the logger of the Startup class.
        Assert.That(_logger.Messages, Has.Some.StartsWith("TF_REATTACH_PROVIDERS="));
    }

    [Test]
    public void Configure_InDevelopment_StillBuildsThePipeline()
    {
        _environment.EnvironmentName = DevelopmentEnvironment;

        RequestDelegate pipeline = Configure(out ServiceProvider provider);

        Assert.That(pipeline, Is.Not.Null);
    }
}
