using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Backtester.Web.Components.Charts;

/// <summary>
/// Étiquette de texte SVG. Écrite en C# parce que Razor réserve la balise « text » et refuse ses attributs.
/// </summary>
public sealed class SvgLabel : ComponentBase
{
    [Parameter]
    public string X { get; set; } = "0";

    [Parameter]
    public string Y { get; set; } = "0";

    [Parameter]
    public string Anchor { get; set; } = "start";

    /// <summary>Vrai : le texte est centré verticalement sur Y.</summary>
    [Parameter]
    public bool Middle { get; set; }

    [Parameter]
    public string Text { get; set; } = "";

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "text");
        builder.AddAttribute(1, "x", X);
        builder.AddAttribute(2, "y", Y);
        builder.AddAttribute(3, "text-anchor", Anchor);
        if (Middle)
        {
            builder.AddAttribute(4, "dominant-baseline", "middle");
        }

        builder.AddAttribute(5, "font-size", "11");
        builder.AddAttribute(6, "fill", "#6b7280");
        builder.AddContent(7, Text);
        builder.CloseElement();
    }
}
