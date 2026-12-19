using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;

namespace StudioWhy.Terraform.Plugin.Testing;

/// <summary>
/// Checks that a type names its formatter the same way twice: <see cref="TerraformTypeOverrideAttribute"/> tells the schema
/// what the formatter writes, and a plain <see cref="MessagePackFormatterAttribute"/> registers it for the wire, because
/// MessagePack's source generator reads only that exact attribute on a type. Nothing in the compiler keeps the two in step,
/// so a test project passes the assemblies it cares about and fails when <see cref="Disagreements(IEnumerable{Assembly})"/> is not empty.
/// A generic type is left out: MessagePack does not register a formatter on a generic type (MsgPack014), so its factory
/// sits in the serializer's chain instead.
/// </summary>
public static class FormatterAttributeAgreement
{
    private const string DisagreementFormat = "{0}: [TerraformTypeOverride] names {1}, but no [MessagePackFormatter] on the type names it.";

    /// <summary>
    /// Returns the non-generic types of <paramref name="assemblies"/> that carry a <see cref="TerraformTypeOverrideAttribute"/>.
    /// A test uses this to show that the scan reached the types it means to check.
    /// </summary>
    /// <param name="assemblies">The assemblies to scan.</param>
    /// <returns>The types with a <see cref="TerraformTypeOverrideAttribute"/>.</returns>
    public static IReadOnlyList<Type> TypesWithAnOverride(IEnumerable<Assembly> assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);
        return TypesWithAnOverride(assemblies.SelectMany(assembly => assembly.GetTypes()));
    }

    /// <summary>
    /// Describes each <see cref="TerraformTypeOverrideAttribute"/> on a non-generic type of <paramref name="assemblies"/>
    /// that no plain <see cref="MessagePackFormatterAttribute"/> on the same type agrees with.
    /// </summary>
    /// <param name="assemblies">The assemblies to scan.</param>
    /// <returns>One message per disagreement, naming the type and the formatter; empty when every type agrees.</returns>
    public static IReadOnlyList<string> Disagreements(IEnumerable<Assembly> assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);
        return Disagreements(assemblies.SelectMany(assembly => assembly.GetTypes()));
    }

    private static List<Type> TypesWithAnOverride(IEnumerable<Type> types)
    {
        return types
            .Where(type => type.IsGenericTypeDefinition == false)
            .Where(type => type.GetCustomAttributes<TerraformTypeOverrideAttribute>(inherit: false).Any())
            .ToList();
    }

    private static List<string> Disagreements(IEnumerable<Type> types)
    {
        List<string> disagreements = [];
        foreach (Type type in TypesWithAnOverride(types))
        {
            foreach (TerraformTypeOverrideAttribute terraformOverride in type.GetCustomAttributes<TerraformTypeOverrideAttribute>(inherit: false))
            {
                bool registered = type.GetCustomAttributes<MessagePackFormatterAttribute>(inherit: false)
                    .Any(attribute => attribute.GetType() == typeof(MessagePackFormatterAttribute) && attribute.FactoryType == terraformOverride.FactoryType);
                if (registered == false)
                {
                    disagreements.Add(string.Format(DisagreementFormat, type.FullName, terraformOverride.FactoryType.FullName));
                }
            }
        }

        return disagreements;
    }
}
