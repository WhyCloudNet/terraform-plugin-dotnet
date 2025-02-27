using System.Reflection;
using Google.Protobuf;
using Microsoft.Extensions.Logging;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;
using StudioWhy.Terraform.Plugin.Schemas.Attributes;
using StudioWhy.Terraform.Plugin.Schemas.Types;
using Tfplugin6;

namespace StudioWhy.Terraform.Plugin.Schemas.Tfplugin6;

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

        Schema.Types.Block block = new()
        {
            Attributes = { GetAttributes(type) },
        };

        return new()
        {
            Version = schemaVersion ?? 0,
            Block = block,
        };
    }

    private IEnumerable<Schema.Types.Attribute> GetAttributes(Type type)
    {
        if (type.IsValueType && Nullable.GetUnderlyingType(type) is Type underlyingType)
        {
            type = underlyingType;
        }
        PropertyInfo[] properties = type.GetProperties();
        return properties.Where(ShouldIncludeProperty).Select(GetAttributeFromProperty);
    }

    private bool ShouldIncludeProperty(PropertyInfo property)
    {
        return !_attributeResolver.ShouldIgnore(property);
    }

    private Schema.Types.Object GetObject(Type type, Schema.Types.Object.Types.NestingMode nestingMode)
    {
        return new()
        {
            Nesting = nestingMode,
            Attributes = { GetAttributes(type) },
        };
    }

    private Schema.Types.Attribute GetAttributeFromProperty(PropertyInfo property)
    {
        string key = _attributeResolver.GetKey(property);
        string description = _attributeResolver.GetDescription(property) ?? string.Empty;
        bool required = _attributeResolver.IsRequired(property);
        bool computed = _attributeResolver.IsComputed(property);
        bool optional = _attributeResolver.IsOptional(property) ?? !required;
        bool sensitive = _attributeResolver.IsSensitive(property);
        bool depricated = _attributeResolver.IsDeprecated(property);
        TerraformType terraformType = _typeBuilder.GetTerraformType(_attributeResolver.GetTerraformTypeOverride(property) ?? property.PropertyType);
        bool isNestedObject = IsNestedObject(terraformType);

        return new()
        {
            Name = key,
            Type = isNestedObject ? ByteString.Empty : ByteString.CopyFromUtf8(terraformType.ToJson()),
            NestedType = isNestedObject ? GetObject(property.PropertyType, GetNestingMode(terraformType)) : null,
            Description = description,
            Required = required,
            Computed = computed,
            Optional = optional,
            Sensitive = sensitive,
            Deprecated = depricated,
        };
    }

    private static bool IsNestedObject(TerraformType tfType)
    {
        if (tfType is not ITerraformObjectType objectType)
        {
            return false;
        }
        return objectType.ValueType is TerraformType.TfObject;
    }

    private static Schema.Types.Object.Types.NestingMode GetNestingMode(TerraformType tfType)
    {
        return tfType switch
        {
            TerraformType.TfObject => Schema.Types.Object.Types.NestingMode.Single,
            TerraformType.TfList => Schema.Types.Object.Types.NestingMode.List,
            TerraformType.TfSet => Schema.Types.Object.Types.NestingMode.Set,
            TerraformType.TfMap => Schema.Types.Object.Types.NestingMode.Map,
            _ => Schema.Types.Object.Types.NestingMode.Invalid,
        };
    }
}
