using Microsoft.Extensions.DependencyInjection;
using StudioWhy.Terraform.Plugin.ProviderConfig;
using StudioWhy.Terraform.Plugin.ProviderConfig.Tfplugin6;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6;
using StudioWhy.Terraform.Plugin.Schemas.Attributes;
using StudioWhy.Terraform.Plugin.Schemas.Tfplugin6;
using StudioWhy.Terraform.Plugin.Schemas.Types;
using StudioWhy.Terraform.Plugin.Schemas.Types.Tfplugin6;
using StudioWhy.Terraform.Plugin.Serialization;

namespace StudioWhy.Terraform.Plugin;

/// <summary>
/// Use the extensions in this class for more granular configuration of the Terraform plugin.
/// For simpler setup, use <see cref="TerraformPluginHost"/>.
/// </summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTerraformPluginCore(this IServiceCollection services)
    {
        services.AddTransient<ITerraformAttributeResolver, TerraformAttributeResolver>();
        services.AddTransient<ITerraformTypeBuilder, TerraformTypeBuilder>();
        services.AddTransient<ISchemaBuilder, SchemaBuilder>();
        services.AddTransient(typeof(ProviderConfigurationHost<>));
        services.AddTransient(typeof(ResourceProviderHost<>));
        services.AddTransient(typeof(DataSourceProviderHost<>));
        services.AddTransient(typeof(IResourceUpgrader<>), typeof(DefaultResourceUpgrader<>));
        services.AddTransient<IDynamicValueSerializer, DefaultDynamicValueSerializer>();
        return services;
    }

    public static IResourceRegistryContext AddTerraformResourceRegistry(this IServiceCollection services)
    {
        services.AddOptions<TerraformPluginHostOptions>().ValidateDataAnnotations();
        services.AddSingleton<ResourceRegistry>();

        ServiceCollectionResourceRegistryContext registryContext = new ServiceCollectionResourceRegistryContext(services);
        return registryContext;
    }

    /// <summary>
    /// Adds a configurator that will be called when configuring this terraform plugin.
    /// </summary>
    public static IServiceCollection AddTerraformProviderConfigurator<TConfig, TProviderConfigurator>(this IServiceCollection services)
        where TProviderConfigurator : IProviderConfigurator<TConfig>
    {
        services.AddSingleton(s => new ProviderConfigurationRegistry(
            ConfigurationSchema: s.GetRequiredService<ISchemaBuilder>().BuildSchema(typeof(TConfig)),
            ConfigurationType: typeof(TConfig)));

        services.AddTransient<IProviderConfigurator<TConfig>>(s => s.GetRequiredService<TProviderConfigurator>());
        return services;
    }
}
