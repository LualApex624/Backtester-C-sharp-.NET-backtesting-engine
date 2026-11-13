namespace Backtester.Web.Strategies;

/// <summary>
/// Declares an adjustable strategy parameter. The UI builds its form by reflection from these attributes;
/// the default value is the property's own value. <see cref="Min"/> and <see cref="Max"/> only apply to numbers.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ParamAttribute : Attribute
{
    public ParamAttribute(string label)
    {
        Label = label;
    }

    public string Label { get; }

    public double Min { get; set; } = double.NaN;

    public double Max { get; set; } = double.NaN;

    public string Description { get; set; } = "";
}

/// <summary>Makes a strategy discoverable by the catalog (identifier, display name, number of assets needed).</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class StrategyInfoAttribute : Attribute
{
    public StrategyInfoAttribute(string id, string displayName)
    {
        Id = id;
        DisplayName = displayName;
    }

    public string Id { get; }

    public string DisplayName { get; }

    public string Description { get; set; } = "";

    /// <summary>Number of assets needed (1 for most strategies, 2 for ratio trading).</summary>
    public int AssetCount { get; set; } = 1;

    /// <summary>Display order in the UI.</summary>
    public int Order { get; set; } = 100;
}
