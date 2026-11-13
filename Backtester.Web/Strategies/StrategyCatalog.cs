using System.Globalization;
using System.Reflection;
using Backtester.Web.Domain;

namespace Backtester.Web.Strategies;

/// <summary>An adjustable strategy parameter, as the UI displays it.</summary>
public sealed record StrategyParameter(
    string PropertyName,
    string Label,
    Type Type,
    double Min,
    double Max,
    object? DefaultValue,
    string Description);

/// <summary>Description of an available strategy.</summary>
public sealed record StrategyDescriptor(
    string Id,
    string DisplayName,
    string Description,
    int AssetCount,
    Type Type,
    IReadOnlyList<StrategyParameter> Parameters);

/// <summary>
/// Discovers by reflection every class marked with <see cref="StrategyInfoAttribute"/> (decision D12):
/// adding a strategy means adding a class, without touching the catalog or the UI.
/// </summary>
public static class StrategyCatalog
{
    private static readonly Lazy<IReadOnlyList<StrategyDescriptor>> AllLazy = new(Discover);

    public static IReadOnlyList<StrategyDescriptor> All => AllLazy.Value;

    public static StrategyDescriptor Get(string id) =>
        All.FirstOrDefault(d => d.Id == id)
        ?? throw new KeyNotFoundException($"Unknown strategy: {id}.");

    /// <summary>Creates a strategy with the given parameters (others keep their default) and binds its symbols.</summary>
    public static IStrategy Create(
        string id,
        IReadOnlyDictionary<string, object>? values = null,
        IReadOnlyList<string>? symbols = null)
    {
        var descriptor = Get(id);
        var strategy = (IStrategy)Activator.CreateInstance(descriptor.Type)!;

        if (values is not null)
        {
            foreach (var (name, raw) in values)
            {
                var parameter = descriptor.Parameters.FirstOrDefault(p => p.PropertyName == name)
                    ?? throw new ArgumentException($"Unknown parameter: {name}.", nameof(values));

                var converted = Convert.ChangeType(raw, parameter.Type, CultureInfo.InvariantCulture);
                if (parameter.Type != typeof(bool))
                {
                    var number = Convert.ToDouble(converted, CultureInfo.InvariantCulture);
                    var tooLow = !double.IsNaN(parameter.Min) && number < parameter.Min;
                    var tooHigh = !double.IsNaN(parameter.Max) && number > parameter.Max;
                    if (tooLow || tooHigh)
                    {
                        throw new ArgumentException(
                            $"Parameter \"{parameter.Label}\" is out of range [{parameter.Min}; {parameter.Max}].",
                            nameof(values));
                    }
                }

                descriptor.Type.GetProperty(name)!.SetValue(strategy, converted);
            }
        }

        if (symbols is not null)
        {
            if (symbols.Count < descriptor.AssetCount)
            {
                throw new ArgumentException(
                    $"\"{descriptor.DisplayName}\" needs {descriptor.AssetCount} asset(s).", nameof(symbols));
            }

            if (strategy is ISymbolBound bound)
            {
                bound.Bind(symbols);
            }
        }

        return strategy;
    }

    private static IReadOnlyList<StrategyDescriptor> Discover()
    {
        var list = new List<(int Order, StrategyDescriptor Descriptor)>();

        foreach (var type in typeof(IStrategy).Assembly.GetTypes())
        {
            var info = type.GetCustomAttribute<StrategyInfoAttribute>();
            if (info is null || type.IsAbstract || !typeof(IStrategy).IsAssignableFrom(type))
            {
                continue;
            }

            var instance = Activator.CreateInstance(type)!;
            var parameters = type.GetProperties()
                .Select(p => (Property: p, Attribute: p.GetCustomAttribute<ParamAttribute>()))
                .Where(x => x.Attribute is not null && x.Property.CanRead && x.Property.CanWrite)
                .Select(x => new StrategyParameter(
                    x.Property.Name,
                    x.Attribute!.Label,
                    x.Property.PropertyType,
                    x.Attribute.Min,
                    x.Attribute.Max,
                    x.Property.GetValue(instance),
                    x.Attribute.Description))
                .ToList();

            list.Add((info.Order, new StrategyDescriptor(
                info.Id, info.DisplayName, info.Description, info.AssetCount, type, parameters)));
        }

        return list.OrderBy(x => x.Order).ThenBy(x => x.Descriptor.Id).Select(x => x.Descriptor).ToList();
    }
}
