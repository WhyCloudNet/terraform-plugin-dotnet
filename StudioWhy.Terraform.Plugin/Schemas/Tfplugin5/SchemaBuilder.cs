using System.Reflection;
using Google.Protobuf;
using Microsoft.Extensions.Logging;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;
using StudioWhy.Terraform.Plugin.Schemas.Attributes;
using StudioWhy.Terraform.Plugin.Schemas.Types;
using Tfplugin5;

namespace StudioWhy.Terraform.Plugin.Schemas.Tfplugin5;

class SchemaBuilder : ISchemaBuilder
{
    private readonly ILogger<SchemaBuilder> _logger;
    private readonly ITerraformTypeBuilder _typeBuilder;
    private readonly ITerraformAttributeResolver _attributeResolver;

    public SchemaBuilder(ILogger<SchemaBuilder> logger, ITerraformTypeBuilder typeBuilder, ITerraformAttributeResolver attributeResolver)
    {
        _logger = logger;
        _typeBuilder = typeBuilder;
        _attributeResolver = attributeResolver;
    }

    public Schema BuildSchema(Type type)
    {
        long? schemaVersion = _attributeResolver.GetSchemaVersion(type);
        if (schemaVersion is null)
        {
            _logger.LogWarning("Missing {Attribute} when generating schema for {TypeName}.", nameof(SchemaVersionAttribute), type.FullName);
        }

        PropertyInfo[] properties = type.GetProperties();

        Schema.Types.Block block = new()
        {
            Attributes = { properties.Where(ShouldIncludeProperty).Select(GetAttributeFromProperty) },
        };

        return new()
        {
            Version = schemaVersion ?? 0,
            Block = block,
        };
    }

    private bool ShouldIncludeProperty(PropertyInfo property)
    {
        return !_attributeResolver.ShouldIgnore(property);
    }

    private Schema.Types.Attribute GetAttributeFromProperty(PropertyInfo property)
    {
        string key = _attributeResolver.GetKey(property);

        string? description = _attributeResolver.GetDescription(property);
        bool required = _attributeResolver.IsRequired(property);
        bool computed = _attributeResolver.IsComputed(property);
        bool optional = _attributeResolver.IsOptional(property) ?? !required;
        bool sensitive = _attributeResolver.IsSensitive(property);
        bool depricated = _attributeResolver.IsDeprecated(property);
        TerraformType terraformType = _typeBuilder.GetTerraformType(property.PropertyType);

        return new Schema.Types.Attribute
        {
            Name = key,
            Type = ByteString.CopyFromUtf8(terraformType.ToJson()),
            Description = description,
            Required = required,
            Computed = computed,
            Optional = optional,
            Sensitive = sensitive,
            Deprecated = depricated,
        };
    }
}
