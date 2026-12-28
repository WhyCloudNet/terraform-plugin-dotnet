using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6;
using StudioWhy.Terraform.Plugin.Test.Services;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test;

/// <summary>
/// Builds the default host of a plugin without starting it, so no port is opened and no Terraform binary is needed.
/// </summary>
[TestFixture(Category = TestCategory.Unit)]
internal class TerraformPluginHost_Tests
{
    private const string ProviderName = "example.com/example/dotnetsample";
    private const string ResourceName = "example_resource";
    private const string DataSourceName = "example_data_source";
    private const string DebugModeArgument = "--DebugMode=true";
    private const string CertificateSubject = "CN=127.0.0.1";
    private const string CertificateIssuer = "CN=root ca";

    private static void Register(IServiceCollection services, IResourceRegistryContext context)
    {
        services.AddSingleton<IResourceProvider<ProtocolTestObject>, FakeProviderBackend>();
        context.RegisterResource<ProtocolTestObject>(ResourceName);
        context.RegisterDataSource<ProtocolTestObject>(DataSourceName);
    }

    private static IHost Build(params string[] args) => TerraformPluginHost.CreateHostBuilder(args, ProviderName, Register).Build();

    [Test]
    public void CreateHostBuilder_WhenTheProviderNameArgumentIsGiven_SetsTheProviderNameFromTheArgument()
    {
        using IHost host = Build();

        Assert.That(host.Services.GetRequiredService<IOptions<TerraformPluginHostOptions>>().Value.FullProviderName, Is.EqualTo(ProviderName));
    }

    [Test]
    public void CreateHostBuilder_WithoutArguments_DoesNotEnableDebugMode()
    {
        using IHost host = Build();

        Assert.That(host.Services.GetRequiredService<IOptions<TerraformPluginHostOptions>>().Value.DebugMode, Is.False);
    }

    [Test]
    public void CreateHostBuilder_WithTheDebugModeArgument_EnablesDebugMode()
    {
        using IHost host = Build(DebugModeArgument);

        Assert.That(host.Services.GetRequiredService<IOptions<TerraformPluginHostOptions>>().Value.DebugMode, Is.True);
    }

    [Test]
    public void CreateHostBuilder_WhenTheProviderNameArgumentIsGiven_WinsOverTheConfiguredName()
    {
        using IHost host = Build("--FullProviderName=example.com/other/name");

        Assert.That(host.Services.GetRequiredService<IOptions<TerraformPluginHostOptions>>().Value.FullProviderName, Is.EqualTo(ProviderName));
    }

    [Test]
    public void CreateHostBuilder_WhenTheAddressIsLoopback_RegistersACertificateForTheLoopbackAddress()
    {
        using IHost host = Build();

        PluginHostCertificate certificate = host.Services.GetRequiredService<PluginHostCertificate>();

        Assert.That(certificate.Certificate.Subject, Is.EqualTo(CertificateSubject));
        Assert.That(certificate.Certificate.Issuer, Is.EqualTo(CertificateIssuer));
        Assert.That(certificate.Certificate.HasPrivateKey, Is.True);
    }

    [Test]
    public void CreateHostBuilder_WhenCalled_RegistersTheCertificateAsASingleton()
    {
        using IHost host = Build();

        Assert.That(host.Services.GetRequiredService<PluginHostCertificate>(), Is.SameAs(host.Services.GetRequiredService<PluginHostCertificate>()));
    }

    [Test]
    public void CreateHostBuilder_CalledTwice_GeneratesADifferentCertificateEachTime()
    {
        using IHost first = Build();
        using IHost second = Build();

        Assert.That(first.Services.GetRequiredService<PluginHostCertificate>().Certificate.Thumbprint, Is.Not.EqualTo(second.Services.GetRequiredService<PluginHostCertificate>().Certificate.Thumbprint));
    }

    [Test]
    public void CreateHostBuilder_WhenCalled_PassesTheRegistryContextToTheConfigureCallback()
    {
        using IHost host = Build();

        ResourceRegistry registry = host.Services.GetRequiredService<ResourceRegistry>();

        Assert.That(registry.Types.Keys, Is.EqualTo(new[] { ResourceName }));
        Assert.That(registry.DataTypes.Keys, Is.EqualTo(new[] { DataSourceName }));
    }

    [Test]
    public void CreateHostBuilder_WhenCalled_RegistersTheCoreServicesOfThePlugin()
    {
        using IHost host = Build();

        Assert.That(host.Services.GetRequiredService<ResourceProviderHost<ProtocolTestObject>>(), Is.Not.Null);
    }

    [Test]
    public void CreateHostBuilder_WithADuplicateRegistration_FailsWhenTheRegistryIsResolved()
    {
        IHost host = TerraformPluginHost.CreateHostBuilder(
            Array.Empty<string>(),
            ProviderName,
            (services, context) =>
            {
                context.RegisterResource<ProtocolTestObject>(ResourceName);
                context.RegisterResource<ProtocolTestObject>(ResourceName);
            }).Build();
        using (host)
        {
            Assert.Throws<ArgumentException>(() => host.Services.GetRequiredService<ResourceRegistry>());
        }
    }
}
