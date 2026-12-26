using Tfplugin5;

namespace StudioWhy.Terraform.Plugin.ProviderConfig.Tfplugin5;

record ProviderConfigurationRegistry(
    Schema ConfigurationSchema,
    Type ConfigurationType);
