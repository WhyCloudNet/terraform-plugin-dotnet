using System;
using System.Linq;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.Test.Services;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test;

/// <summary>
/// The line Terraform reads from stdout to connect to the plugin, split into the five fields of the go-plugin handshake.
/// </summary>
internal sealed record HandshakeLine(string CoreProtocolVersion, string AppProtocolVersion, string Network, string Address, string Protocol, string Certificate)
{
    private const char Separator = '|';
    private const int FieldCount = 6;

    public static HandshakeLine Parse(string line)
    {
        string[] fields = line.Split(Separator);
        Assert.That(fields, Has.Length.EqualTo(FieldCount), "The handshake line must have six fields: " + line);
        return new HandshakeLine(fields[0], fields[1], fields[2], fields[3], fields[4], fields[5]);
    }
}

[TestFixture(Category = TestCategory.Unit)]
internal class HostApplicationLifetimeExtensions_Tests
{
    private const string ProviderName = "example.com/example/dotnetsample";
    private const int ServerPort = 5344;
    private const string CoreProtocolVersion = "1";
    private const string AppProtocolVersionPrinted = "5";
    private const string Network = "tcp";
    private const string Protocol = "grpc";
    private const string LoopbackAddress = "127.0.0.1";
    private const string OtherHost = "10.1.2.3";

    private FakeHostApplicationLifetime _lifetime;
    private RecordingLogger _logger;
    private FakeServerAddressesFeature _addresses;
    private FeatureCollection _features;
    private ServiceCollection _services;
    private TerraformPluginHostOptions _options;

    [SetUp]
    public void SetUp()
    {
        _lifetime = new FakeHostApplicationLifetime();
        _logger = new RecordingLogger();
        _addresses = new FakeServerAddressesFeature();
        _addresses.Addresses.Add($"https://localhost:{ServerPort}");
        _features = new FeatureCollection();
        _features.Set<IServerAddressesFeature>(_addresses);
        _services = new ServiceCollection();
        _options = new TerraformPluginHostOptions { FullProviderName = ProviderName };
    }

    private static byte[] DecodeUnpaddedBase64(string value)
    {
        string padded = value.PadRight(value.Length + ((4 - (value.Length % 4)) % 4), '=');
        return Convert.FromBase64String(padded);
    }

    private IApplicationBuilder CreateApp() => new ApplicationBuilder(_services.BuildServiceProvider(), _features);

    private void InitializeAndStart()
    {
        _lifetime.InitializeTerraformPlugin(_logger, CreateApp(), Options.Create(_options));
        _lifetime.NotifyStarted();
    }

    [Test]
    public void InitializeTerraformPlugin_ReturnsTheSameLifetime()
    {
        IHostApplicationLifetime returned = _lifetime.InitializeTerraformPlugin(_logger, CreateApp(), Options.Create(_options));

        Assert.That(returned, Is.SameAs(_lifetime));
    }

    [Test]
    public void InitializeTerraformPlugin_BeforeTheApplicationStarted_PrintsNothing()
    {
        _lifetime.InitializeTerraformPlugin(_logger, CreateApp(), Options.Create(_options));

        Assert.That(_logger.Messages, Is.Empty);
    }

    [Test]
    public void InitializeTerraformPlugin_AfterStart_PrintsOneHandshakeLineWithEveryField()
    {
        PluginHostCertificate certificate = new PluginHostCertificate(CertificateGenerator.GenerateSelfSignedCertificate("CN=127.0.0.1", "CN=root ca", CertificateGenerator.GeneratePrivateKey()));
        _services.AddSingleton(certificate);

        InitializeAndStart();

        Assert.That(_logger.Messages, Has.Count.EqualTo(1));
        HandshakeLine line = HandshakeLine.Parse(_logger.Messages[0]);
        Assert.That(line.CoreProtocolVersion, Is.EqualTo(CoreProtocolVersion));

        // Characterizes today's behavior: the plugin serves tfplugin6 but advertises application protocol 5.
        Assert.That(line.AppProtocolVersion, Is.EqualTo(AppProtocolVersionPrinted));
        Assert.That(line.Network, Is.EqualTo(Network));
        Assert.That(line.Address, Is.EqualTo($"{LoopbackAddress}:{ServerPort}"));
        Assert.That(line.Protocol, Is.EqualTo(Protocol));
        Assert.That(DecodeUnpaddedBase64(line.Certificate), Is.EqualTo(certificate.Certificate.RawData));
    }

    [Test]
    public void InitializeTerraformPlugin_AfterStart_PrintsTheCertificateWithoutBase64Padding()
    {
        _services.AddSingleton(new PluginHostCertificate(CertificateGenerator.GenerateSelfSignedCertificate("CN=127.0.0.1", "CN=root ca", CertificateGenerator.GeneratePrivateKey())));

        InitializeAndStart();

        Assert.That(HandshakeLine.Parse(_logger.Messages[0]).Certificate, Does.Not.Contain("="));
    }

    [Test]
    public void InitializeTerraformPlugin_ForAHostThatIsNotLocalhost_KeepsTheHost()
    {
        _addresses.Addresses.Clear();
        _addresses.Addresses.Add($"https://{OtherHost}:{ServerPort}");
        _services.AddSingleton(new PluginHostCertificate(CertificateGenerator.GenerateSelfSignedCertificate("CN=127.0.0.1", "CN=root ca", CertificateGenerator.GeneratePrivateKey())));

        InitializeAndStart();

        Assert.That(HandshakeLine.Parse(_logger.Messages[0]).Address, Is.EqualTo($"{OtherHost}:{ServerPort}"));
    }

    [Test]
    public void InitializeTerraformPlugin_WithSeveralAddresses_UsesTheFirst()
    {
        _addresses.Addresses.Add($"https://{OtherHost}:{ServerPort + 1}");
        _services.AddSingleton(new PluginHostCertificate(CertificateGenerator.GenerateSelfSignedCertificate("CN=127.0.0.1", "CN=root ca", CertificateGenerator.GeneratePrivateKey())));

        InitializeAndStart();

        Assert.That(HandshakeLine.Parse(_logger.Messages[0]).Address, Is.EqualTo($"{LoopbackAddress}:{ServerPort}"));
    }

    [Test]
    public void InitializeTerraformPlugin_InDebugMode_PrintsTheReattachVariableAndNoCertificate()
    {
        _options.DebugMode = true;

        InitializeAndStart();

        Assert.That(_logger.Messages, Has.Count.EqualTo(2));
        Assert.That(_logger.Messages[0], Does.StartWith("Debug mode enabled (no certificate)."));
        const string Prefix = "TF_REATTACH_PROVIDERS=";
        Assert.That(_logger.Messages[1], Does.StartWith(Prefix));
        using JsonDocument reattach = JsonDocument.Parse(_logger.Messages[1].Substring(Prefix.Length));
        JsonElement provider = reattach.RootElement.GetProperty(ProviderName);
        Assert.That(provider.GetProperty("Protocol").GetString(), Is.EqualTo(Protocol));
        Assert.That(provider.GetProperty("Pid").GetInt32(), Is.EqualTo(Environment.ProcessId));
        Assert.That(provider.GetProperty("Test").GetBoolean(), Is.True);
        Assert.That(provider.GetProperty("Addr").GetProperty("Network").GetString(), Is.EqualTo(Network));
        Assert.That(provider.GetProperty("Addr").GetProperty("String").GetString(), Is.EqualTo($"{LoopbackAddress}:{ServerPort}"));
        Assert.That(provider.EnumerateObject().Count(), Is.EqualTo(4));
    }

    [Test]
    public void InitializeTerraformPlugin_WithoutACertificateOutsideDebugMode_ThrowsWhenTheApplicationStarts()
    {
        Assert.Throws<AggregateException>(InitializeAndStart);

        Assert.That(_logger.Messages, Is.Empty);
    }

    [Test]
    public void InitializeTerraformPlugin_WithoutServerAddresses_ThrowsWhenTheApplicationStarts()
    {
        _features.Set<IServerAddressesFeature>(null);

        AggregateException exception = Assert.Throws<AggregateException>(InitializeAndStart);

        Assert.That(exception.InnerException, Is.TypeOf<InvalidOperationException>());
        Assert.That(exception.InnerException.Message, Does.Contain(nameof(IServerAddressesFeature)));
    }
}
