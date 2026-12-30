using SharpAstrology.Enums;

namespace SharpAstrology.BlazorComponents;

/// <summary>The colors of a western chart. Every value can be anything CSS accepts as a color.</summary>
public sealed class WesternAstrologyChartStyleOptions
{
    /// <summary>The color of the planets of the chart.</summary>
    public string ColorPlanets { get; set; } = "#040E23FF";

    /// <summary>
    /// The color of the planets of the comparator chart. The default is the color the body graph of
    /// SharpAstrology.HumanDesign.BlazorComponents gives its second chart.
    /// </summary>
    public string ColorComparatorPlanets { get; set; } = "#ff4081";

    public string HoverColorSign { get; set; } = "rgba(0, 255, 255, 0.4)";
    public string HoverColorHouse { get; set; } = "rgba(0, 255, 255, 0.4)";
    public string HoverColorPlanets { get; set; } = "rgba(0, 255, 255, 0.4)";
    public string HoverColorAspects { get; set; } = "rgba(0, 255, 255, 0.4)";
    public string ColorFireSign { get; set; } = "red";
    public string ColorWaterSign { get; set; } = "blue";
    public string ColorAirSign { get; set; } = "darkgoldenrod";
    public string ColorEarthSign { get; set; } = "green";

    /// <summary>The color per aspect. An aspect the map leaves out is drawn in black.</summary>
    public Dictionary<Aspects,string> AspectsColorMap { get; set; } = new()
    {
        [Aspects.Conjunction] = "red",
        [Aspects.Opposition] = "red",
        [Aspects.Sextile] = "blue",
        [Aspects.Square] = "red",
        [Aspects.Trine] = "blue",
        [Aspects.Quincunx] = "green",
        [Aspects.Quintile] = "green",
        [Aspects.SemiSextile] = "green",
        [Aspects.None] = "transparent"
    };
}