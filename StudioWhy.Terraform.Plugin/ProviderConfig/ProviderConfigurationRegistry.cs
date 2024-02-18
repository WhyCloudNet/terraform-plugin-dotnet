using Tfplugin5;

namespace StudioWhy.Terraform.Plugin.ProviderConfig;

record ProviderConfigurationRegistry(
    Schema ConfigurationSchema,
    Type ConfigurationType);
