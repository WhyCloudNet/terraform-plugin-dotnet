using Tfplugin6;

namespace StudioWhy.Terraform.Plugin.ProviderConfig.Tfplugin6;

record ProviderConfigurationRegistry(
    Schema ConfigurationSchema,
    Type ConfigurationType);
