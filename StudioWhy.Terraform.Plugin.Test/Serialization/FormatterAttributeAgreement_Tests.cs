using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MessagePack;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;
using StudioWhy.Terraform.Plugin.Serialization;
using StudioWhy.Terraform.Plugin.Test.ResourceProvider;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.Serialization;

/// <summary>
/// Covers <see cref="FormatterAttributeAgreement"/> with sample types in this assembly: agreeing, drifted and unregistered
/// types, a generic type that the check leaves out, and a type whose only override is on a property.
/// </summary>
[TestFixture(TestOf = typeof(FormatterAttributeAgreement), Category = TestCategory.Unit)]
internal class FormatterAttributeAgreement_Tests
{
    private const string SamplePrefix = "StudioWhy.Terraform.Plugin.Test.Serialization.FormatterAttributeAgreement_Tests+";

    private const string DriftedDisagreement = SamplePrefix + "Drifted: [TerraformTypeOverride] names StudioWhy.Terraform.Plugin.Serialization.ComputedStringValueFormatter, but no [MessagePackFormatter] on the type names it.";
    private const string UnregisteredDisagreement = SamplePrefix + "Unregistered: [TerraformTypeOverride] names StudioWhy.Terraform.Plugin.Serialization.ComputedStringValueFormatter, but no [MessagePackFormatter] on the type names it.";

    private static readonly Assembly[] ThisAssembly = [typeof(FormatterAttributeAgreement_Tests).Assembly];

    [TerraformTypeOverride(typeof(ComputedStringValueFormatter), TerraformType = typeof(string))]
    [MessagePackFormatter(typeof(ComputedStringValueFormatter))]
    public enum Agreeing
    {
        One,
    }

    [TerraformTypeOverride(typeof(ComputedStringValueFormatter), TerraformType = typeof(string))]
    [MessagePackFormatter(typeof(WrappedValueFormatterFactory))]
    public enum Drifted
    {
        One,
    }

    [TerraformTypeOverride(typeof(ComputedStringValueFormatter), TerraformType = typeof(string))]
    public enum Unregistered
    {
        One,
    }

    [Test]
    public void TypesWithAnOverride_ForAnAssemblyWithSampleTypes_IncludesEachNonGenericTypeWithATypeOverride()
    {
        IReadOnlyList<Type> types = FormatterAttributeAgreement.TypesWithAnOverride(ThisAssembly);

        Assert.That(types, Does.Contain(typeof(Agreeing)));
        Assert.That(types, Does.Contain(typeof(Drifted)));
        Assert.That(types, Does.Contain(typeof(Unregistered)));
        Assert.That(types, Does.Contain(typeof(Schemas.Types.Tfplugin6TerraformTypeBuilder_Tests.TimestampValue)));
    }

    [Test]
    public void TypesWithAnOverride_ForAGenericTypeOrAPropertyOverride_LeavesTheTypeOut()
    {
        IReadOnlyList<Type> types = FormatterAttributeAgreement.TypesWithAnOverride(ThisAssembly);

        Assert.That(types, Does.Not.Contain(typeof(GenericUnregistered<>)));
        Assert.That(types, Does.Not.Contain(typeof(PropertyOverrideOnly)));
    }

    [Test]
    public void Disagreements_ForTypesWhoseAttributesNameTheSameFormatter_DoesNotNameTheAgreeingType()
    {
        IReadOnlyList<string> disagreements = FormatterAttributeAgreement.Disagreements(ThisAssembly);

        Assert.That(disagreements.Where(disagreement => disagreement.StartsWith(SamplePrefix + nameof(Agreeing) + ":", StringComparison.Ordinal)), Is.Empty);
        Assert.That(typeof(Agreeing).FullName, Is.EqualTo(SamplePrefix + nameof(Agreeing)));
    }

    [Test]
    public void Disagreements_ForATypeWhoseAttributesNameDifferentFormatters_NamesTheTypeAndTheFormatter()
    {
        IReadOnlyList<string> disagreements = FormatterAttributeAgreement.Disagreements(ThisAssembly);

        Assert.That(disagreements, Does.Contain(DriftedDisagreement));
    }

    [Test]
    public void Disagreements_ForATypeWithoutAMessagePackFormatter_NamesTheTypeAndTheFormatter()
    {
        IReadOnlyList<string> disagreements = FormatterAttributeAgreement.Disagreements(ThisAssembly);

        Assert.That(disagreements, Does.Contain(UnregisteredDisagreement));
    }

    [Test]
    public void Disagreements_ForAGenericTypeWithoutAMessagePackFormatter_DoesNotNameTheGenericType()
    {
        IReadOnlyList<string> disagreements = FormatterAttributeAgreement.Disagreements(ThisAssembly);

        Assert.That(disagreements.Where(disagreement => disagreement.Contains(nameof(GenericUnregistered<>), StringComparison.Ordinal)), Is.Empty);
    }

    [Test]
    public void Disagreements_ForNoAssemblies_IsEmpty()
    {
        Assert.That(FormatterAttributeAgreement.Disagreements([]), Is.Empty);
        Assert.That(FormatterAttributeAgreement.TypesWithAnOverride([]), Is.Empty);
    }

    [Test]
    public void Disagreements_ForNullAssemblies_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => FormatterAttributeAgreement.Disagreements(null));
        Assert.Throws<ArgumentNullException>(() => FormatterAttributeAgreement.TypesWithAnOverride(null));
    }

    [TerraformTypeOverride(typeof(ComputedStringValueFormatter), TerraformType = typeof(string))]
    public class GenericUnregistered<T>
    {
    }

    public class PropertyOverrideOnly
    {
        [TerraformTypeOverride(typeof(ComputedStringValueFormatter), TerraformType = typeof(string))]
        public string Value { get; set; }
    }
}
