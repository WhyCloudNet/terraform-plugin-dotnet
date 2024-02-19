using System.Reflection;
using Google.Protobuf;
using Microsoft.Extensions.Logging;
using StudioWhy.Terraform.Plugin.Resources;
using StudioWhy.Terraform.Plugin.Schemas.Attributes;
using StudioWhy.Terraform.Plugin.Schemas.Types;
using Tfplugin5;

namespace StudioWhy.Terraform.Plugin.Schemas;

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
        var schemaVersionAttribute = type.GetCustomAttribute<SchemaVersionAttribute>();
        if (schemaVersionAttribute == null)
        {
            _logger.LogWarning($"Missing {nameof(SchemaVersionAttribute)} when generating schema for {type.FullName}.");
        }

        var properties = type.GetProperties();

        var block = new Schema.Types.Block();
        foreach (PropertyInfo property in properties)
        {
            if (_attributeResolver.ShouldIgnore(property))
            {
                continue;
            }

            string key = _attributeResolver.GetKey(property);

            string? description = _attributeResolver.GetDescription(property);
            bool required = _attributeResolver.IsRequired(property);
            bool computed = _attributeResolver.IsComputed(property);
            bool optional = _attributeResolver.IsOptional(property) ?? !required;
            TerraformType terraformType = _typeBuilder.GetTerraformType(property.PropertyType);

            block.Attributes.Add(new Schema.Types.Attribute
            {
                Name = key,
                Type = ByteString.CopyFromUtf8(terraformType.ToJson()),
                Description = description,
                Required = required,
                Computed = computed,
                Optional = optional,
            });
        }

        return new Schema
        {
            Version = schemaVersionAttribute?.SchemaVersion ?? 0,
            Block = block,
        };
    }
}
