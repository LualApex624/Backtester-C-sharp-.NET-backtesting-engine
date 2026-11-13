namespace Backtester.Web.Strategies;

/// <summary>
/// Déclare un paramètre de stratégie réglable. L'interface génère son formulaire par réflexion à partir de ces attributs ;
/// la valeur par défaut est celle de la propriété. <see cref="Min"/> et <see cref="Max"/> ne s'appliquent qu'aux nombres.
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

/// <summary>Rend une stratégie découvrable par le catalogue (identifiant, nom affiché, nombre d'actifs nécessaires).</summary>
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

    /// <summary>Nombre d'actifs nécessaires (1 pour la plupart, 2 pour le ratio trading).</summary>
    public int AssetCount { get; set; } = 1;

    /// <summary>Ordre d'affichage dans l'interface.</summary>
    public int Order { get; set; } = 100;
}
