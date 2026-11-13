using System.Globalization;
using System.Reflection;
using Backtester.Web.Domain;

namespace Backtester.Web.Strategies;

/// <summary>Un paramètre réglable d'une stratégie, tel que l'interface l'affiche.</summary>
public sealed record StrategyParameter(
    string PropertyName,
    string Label,
    Type Type,
    double Min,
    double Max,
    object? DefaultValue,
    string Description);

/// <summary>Description d'une stratégie disponible.</summary>
public sealed record StrategyDescriptor(
    string Id,
    string DisplayName,
    string Description,
    int AssetCount,
    Type Type,
    IReadOnlyList<StrategyParameter> Parameters);

/// <summary>
/// Découvre par réflexion toutes les classes marquées <see cref="StrategyInfoAttribute"/> (décision D12) :
/// ajouter une stratégie, c'est ajouter une classe, sans toucher au catalogue ni à l'interface.
/// </summary>
public static class StrategyCatalog
{
    private static readonly Lazy<IReadOnlyList<StrategyDescriptor>> AllLazy = new(Discover);

    public static IReadOnlyList<StrategyDescriptor> All => AllLazy.Value;

    public static StrategyDescriptor Get(string id) =>
        All.FirstOrDefault(d => d.Id == id)
        ?? throw new KeyNotFoundException($"Stratégie inconnue : {id}.");

    /// <summary>Crée une stratégie avec les paramètres donnés (les autres gardent leur valeur par défaut) et lie ses symboles.</summary>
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
                    ?? throw new ArgumentException($"Paramètre inconnu : {name}.", nameof(values));

                var converted = Convert.ChangeType(raw, parameter.Type, CultureInfo.InvariantCulture);
                if (parameter.Type != typeof(bool))
                {
                    var number = Convert.ToDouble(converted, CultureInfo.InvariantCulture);
                    var tooLow = !double.IsNaN(parameter.Min) && number < parameter.Min;
                    var tooHigh = !double.IsNaN(parameter.Max) && number > parameter.Max;
                    if (tooLow || tooHigh)
                    {
                        throw new ArgumentException(
                            $"Paramètre « {parameter.Label} » hors limites [{parameter.Min} ; {parameter.Max}].",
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
                    $"« {descriptor.DisplayName} » nécessite {descriptor.AssetCount} actif(s).", nameof(symbols));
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
