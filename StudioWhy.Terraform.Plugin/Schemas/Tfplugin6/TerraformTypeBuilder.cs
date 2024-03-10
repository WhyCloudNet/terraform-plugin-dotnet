using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;

namespace StudioWhy.Terraform.Plugin.Schemas.Types.Tfplugin6;

public class TerraformTypeBuilder : ITerraformTypeBuilder
{
    protected static readonly Type[] _tupleTypes =
    [
        typeof(Tuple<>),
        typeof(Tuple<,>),
        typeof(Tuple<,,>),
        typeof(Tuple<,,,>),
        typeof(Tuple<,,,,>),
        typeof(Tuple<,,,,,>),
        typeof(Tuple<,,,,,,>),
        typeof(Tuple<,,,,,,,>),
    ];

    public virtual TerraformType GetTerraformType(Type t)
    {
        if (t.IsValueType && Nullable.GetUnderlyingType(t) is Type underlyingType)
        {
            t = underlyingType;
        }

        Type? overrideType = t.GetCustomAttribute<TerraformTypeOverrideAttribute>()?.TerraformType;
        if (overrideType is not null)
        {
            return GetTerraformType(overrideType);
        }

        if (t == typeof(string))
        {
            return new TerraformType.TfString();
        }

        if (t == typeof(int) || t == typeof(float) || t == typeof(double) || t.IsEnum)
        {
            return new TerraformType.TfNumber();
        }

        if (t == typeof(bool))
        {
            return new TerraformType.TfBool();
        }

        Type? genericType = t.IsGenericType ? t.GetGenericTypeDefinition() : null;

        foreach (Type tupleType in _tupleTypes)
        {
            if (TryGetTupleType(tupleType, genericType, t, out TerraformType.TfTuple? tfType))
            {
                return tfType;
            }
        }

        Dictionary<Type, Type> genericInterfaces = t.GetInterfaces()
            .Where(x => x.IsGenericType)
            .GroupBy(x => x.GetGenericTypeDefinition())
            .ToDictionary(x => x.Key, x => x.First());

        if (genericInterfaces.TryGetValue(typeof(IDictionary<,>), out var dictType))
        {
            TerraformType valueType = GetTerraformType(dictType.GenericTypeArguments[1]);
            return new TerraformType.TfMap(valueType);
        }

        if (genericInterfaces.TryGetValue(typeof(ISet<>), out var setType))
        {
            TerraformType elementType = GetTerraformType(setType.GenericTypeArguments.Single());
            return new TerraformType.TfSet(elementType);
        }

        if (genericInterfaces.TryGetValue(typeof(ICollection<>), out var collectionType))
        {
            TerraformType elementType = GetTerraformType(collectionType.GenericTypeArguments.Single());
            return new TerraformType.TfList(elementType);
        }

        return GetTerraformTypeAsObject(t);
    }

    private bool TryGetTupleType(Type tupleType, Type? genericType, Type t, [NotNullWhen(true)] out TerraformType.TfTuple? tfType)
    {
        if (genericType != tupleType)
        {
            tfType = default;
            return false;
        }

        ImmutableList<TerraformType> elementTypes = t.GenericTypeArguments.Select(GetTerraformType).ToImmutableList();
        tfType = new(elementTypes);
        return true;
    }

    private TerraformType GetTerraformTypeAsObject(Type t)
    {
        if (t.GetCustomAttribute<MessagePackObjectAttribute>() is null)
        {
            throw new InvalidOperationException($"Type {t.Name} is represented as a Terraform object, but is missing a {nameof(MessagePackObjectAttribute)} attribute.");
        }

        var properties = t.GetProperties().Where(prop => prop.GetCustomAttribute<IgnoreMemberAttribute>() is null);
        var attrTypes = properties.ToDictionary(
            prop => prop.GetCustomAttribute<KeyAttribute>()?.StringKey ?? throw new InvalidOperationException($"Missing {nameof(KeyAttribute)} on {prop.Name} in {t.Name}."),
            prop => GetTerraformType(prop.GetCustomAttribute<TerraformTypeOverrideAttribute>()?.TerraformType ?? prop.PropertyType));
        var optionalAttrs = properties.Where(x => !ITerraformTypeBuilder.IsRequiredAttribute(x)).Select(x => x.GetCustomAttribute<KeyAttribute>()?.StringKey ?? throw new InvalidOperationException($"Missing {nameof(KeyAttribute)} on {x.Name} in {t.Name}.")).ToList();
        return new TerraformType.TfObject(attrTypes.ToImmutableDictionary(), optionalAttrs.ToImmutableHashSet());
    }
}
