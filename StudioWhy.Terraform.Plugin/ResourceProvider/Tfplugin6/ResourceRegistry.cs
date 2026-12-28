using StudioWhy.Terraform.Plugin.Schemas.Tfplugin6;
using Tfplugin6;

namespace StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6;

class ResourceRegistry
{
    public ResourceRegistry(
        ISchemaBuilder schemaBulder,
        IEnumerable<ResourceRegistryRegistration> resourceRegistrations,
        IEnumerable<DataSourceRegistryRegistration> dataSourceRegistrations)
    {
        foreach (ResourceRegistryRegistration registration in resourceRegistrations)
        {
            Schemas.Add(registration.ResourceName, schemaBulder.BuildSchema(registration.Type));
            Types.Add(registration.ResourceName, registration.Type);
        }
        foreach (DataSourceRegistryRegistration registration in dataSourceRegistrations)
        {
            DataSchemas.Add(registration.ResourceName, schemaBulder.BuildSchema(registration.Type));
            DataTypes.Add(registration.ResourceName, registration.Type);
        }
    }

    public Dictionary<string, Schema> Schemas { get; } = new Dictionary<string, Schema>();

    public Dictionary<string, Schema> DataSchemas { get; } = new Dictionary<string, Schema>();

    public Dictionary<string, Type> Types { get; } = new Dictionary<string, Type>();

    public Dictionary<string, Type> DataTypes { get; } = new Dictionary<string, Type>();
}
