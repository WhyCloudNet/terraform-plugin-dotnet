using System.Collections.Immutable;

namespace StudioWhy.Terraform.Plugin.Schemas.Types;

public abstract record TerraformType
{
    // Prevent external derived classes.
    private TerraformType()
    {
    }

    /// <summary>
    /// Returns the Terraform JSON representation of this type.
    /// </summary>
    public abstract string ToJson();

    public sealed record TfString() : TerraformType()
    {
        public override string ToJson() => "\"string\"";
    }

    public sealed record TfNumber() : TerraformType()
    {
        public override string ToJson() => "\"number\"";
    }

    public sealed record TfBool() : TerraformType()
    {
        public override string ToJson() => "\"bool\"";
    }

    public sealed record TfMap(TerraformType ValueType) : TerraformType(), ITerraformObjectType
    {
        public override string ToJson() => $"""["map",{ValueType.ToJson()}]""";
    }

    public sealed record TfList(TerraformType ValueType) : TerraformType(), ITerraformObjectType
    {
        public override string ToJson() => $"""["list",{ValueType.ToJson()}]""";
    }

    public sealed record TfSet(TerraformType ValueType) : TerraformType(), ITerraformObjectType
    {
        public override string ToJson() => $"""["set",{ValueType.ToJson()}]""";
    }

    public sealed record TfTuple : TerraformType
    {
        public TfTuple(ImmutableList<TerraformType> elementTypes)
        {
            ElementTypes = elementTypes;
        }

        public ImmutableList<TerraformType> ElementTypes { get; }

        public override string ToJson()
        {
            string elementTypes = string.Join(",", ElementTypes.Select(x => x.ToJson()));
            return $"[\"tuple\",[{elementTypes}]]";
        }

        public bool Equals(TfTuple? other)
        {
            if (other is null)
            {
                return false;
            }

            return ElementTypes.Count == other.ElementTypes.Count &&
                !ElementTypes.Except(other.ElementTypes).Any();
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;

                foreach (TerraformType element in ElementTypes)
                {
                    hash = hash * 31 + element.GetHashCode();
                }

                return hash;
            }
        }
    }

    public sealed record TfObject : TerraformType, ITerraformObjectType
    {
        public TfObject(
            ImmutableDictionary<string, TerraformType> attributes,
            ImmutableHashSet<string> optionalAttributes)
        {
            if (optionalAttributes.Except(attributes.Keys).Any())
            {
                throw new ArgumentException(
                    $"{nameof(optionalAttributes)} contain an element that is not defined in {nameof(attributes)}.",
                    nameof(optionalAttributes));
            }

            Attributes = attributes;
            OptionalAttributes = optionalAttributes;
        }

        public ImmutableDictionary<string, TerraformType> Attributes { get; }

        public ImmutableHashSet<string> OptionalAttributes { get; }

        TerraformType ITerraformObjectType.ValueType => this;

        public override string ToJson()
        {
            string attrTypes = string.Join(",", Attributes.OrderBy(x => x.Key).Select(x => $"\"{x.Key}\":{x.Value.ToJson()}"));
            string optionalAttrs = string.Join(",", OptionalAttributes.OrderBy(x => x).Select(x => $"\"{x}\""));
            return $"[\"object\",{{{attrTypes}}},[{optionalAttrs}]]";
        }

        public bool Equals(TfObject? other)
        {
            if (other is null)
            {
                return false;
            }

            return OptionalAttributes.SetEquals(other.OptionalAttributes) &&
                Attributes.Count == other.Attributes.Count &&
                !Attributes.Except(other.Attributes).Any();
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;

                foreach (KeyValuePair<string, TerraformType> element in Attributes)
                {
                    hash = hash * 31 + element.GetHashCode();
                }

                foreach (string element in OptionalAttributes)
                {
                    hash = hash * 31 + element.GetHashCode();
                }

                return hash;
            }
        }
    }
}
