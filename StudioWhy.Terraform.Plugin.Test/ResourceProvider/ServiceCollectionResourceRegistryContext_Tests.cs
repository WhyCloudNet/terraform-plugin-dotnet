using System;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.Test.Services;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

/// <summary>
/// A resource type that is not public, which a provider cannot register.
/// </summary>
internal class HiddenResource
{
}

[TestFixture]
[Category(TestCategory.Unit)]
internal class ServiceCollectionResourceRegistryContext_Tests
{
    private const string ResourceName = "example_resource";
    private const string DataSourceName = "example_data_source";

    private ServiceCollection _services;
    private ServiceCollectionResourceRegistryContext _context;

    [SetUp]
    public void SetUp()
    {
        _services = new ServiceCollection();
        _context = new ServiceCollectionResourceRegistryContext(_services);
    }

    [Test]
    public void RegisterResource_AddsARegistrationWithTheNameAndTheType()
    {
        _context.RegisterResource<ProtocolTestObject>(ResourceName);

        ResourceRegistryRegistration[] registrations = _services.BuildServiceProvider().GetServices<ResourceRegistryRegistration>().ToArray();
        Assert.That(registrations, Is.EqualTo(new[] { new ResourceRegistryRegistration(ResourceName, typeof(ProtocolTestObject)) }));
    }

    [Test]
    public void RegisterDataSource_AddsARegistrationWithTheNameAndTheType()
    {
        _context.RegisterDataSource<ProtocolTestObject>(DataSourceName);

        DataSourceRegistryRegistration[] registrations = _services.BuildServiceProvider().GetServices<DataSourceRegistryRegistration>().ToArray();
        Assert.That(registrations, Is.EqualTo(new[] { new DataSourceRegistryRegistration(DataSourceName, typeof(ProtocolTestObject)) }));
    }

    [Test]
    public void RegisterResource_DoesNotAddADataSourceRegistration()
    {
        _context.RegisterResource<ProtocolTestObject>(ResourceName);

        Assert.That(_services.BuildServiceProvider().GetServices<DataSourceRegistryRegistration>(), Is.Empty);
    }

    [Test]
    public void RegisterResource_WithTheSameNameTwice_AddsBothRegistrations()
    {
        // The duplicate is rejected later, when the registry is built from the registrations.
        _context.RegisterResource<ProtocolTestObject>(ResourceName);
        _context.RegisterResource<ProtocolTestObject>(ResourceName);

        Assert.That(_services.BuildServiceProvider().GetServices<ResourceRegistryRegistration>().Count(), Is.EqualTo(2));
    }

    [Test]
    public void RegisterResource_ForATypeThatIsNotPublic_ThrowsAndAddsNothing()
    {
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => _context.RegisterResource<HiddenResource>(ResourceName));

        Assert.That(exception.Message, Does.Contain(typeof(HiddenResource).FullName).And.Contain("must be public"));
        Assert.That(_services, Is.Empty);
    }

    [Test]
    public void RegisterDataSource_ForATypeThatIsNotPublic_ThrowsAndAddsNothing()
    {
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => _context.RegisterDataSource<HiddenResource>(DataSourceName));

        Assert.That(exception.Message, Does.Contain(typeof(HiddenResource).FullName).And.Contain("must be public"));
        Assert.That(_services, Is.Empty);
    }

    [Test]
    public void RegisterResource_ForAPublicNestedType_Throws()
    {
        // Characterizes today's behavior: only a top level public type passes, because Type.IsPublic is false for a nested type.
        Assert.Throws<InvalidOperationException>(() => _context.RegisterResource<PublicNestedResource>(ResourceName));
    }

    public class PublicNestedResource
    {
    }
}
