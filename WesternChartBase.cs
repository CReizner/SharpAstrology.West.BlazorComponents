using System.Globalization;
using Microsoft.AspNetCore.Components;
using SharpAstrology.DataModels;
using SharpAstrology.Enums;
using SharpAstrology.ExtensionMethods;
using SharpAstrology.Utility;

namespace SharpAstrology.BlazorComponents;

/// <summary>What all western charts have in common, whichever way they are drawn.</summary>
public abstract class WesternChartBase : ComponentBase
{
    /// <summary>The four ends of the cross, without the vertex.</summary>
    internal static readonly Cross[] Axes = [Cross.Asc, Cross.Ic, Cross.Dc, Cross.Mc];

    /// <summary>
    /// The axes that can have aspects. The other two are always opposite, so theirs would only repeat them.
    /// </summary>
    private static readonly Cross[] AxesWithAspects = [Cross.Asc, Cross.Mc];

    private Dictionary<Planets, Dictionary<Planets, Aspects>> _aspects = new();
    private Dictionary<Planets, Dictionary<Planets, Aspects>>? _aspectsToOther;

    [Parameter] public string Width { get; set; } = "100%";

    [Parameter] public IEnumerable<Aspects> IncludeAspects { get; set; } =
        [Aspects.Conjunction, Aspects.Opposition, Aspects.Sextile, Aspects.Square, Aspects.Trine];

    /// <summary>Tells what was clicked, a planet, a sign, a house, an axis or an aspect.</summary>
    [Parameter] public EventCallback<Enum> OnClickCallback { get; set; }

    /// <summary>
    /// Tells which planet of <see cref="ComparatorChart"/> was clicked. Without it
    /// <see cref="OnClickCallback"/> reports these planets too, and nothing tells the two charts apart.
    /// </summary>
    [Parameter] public EventCallback<Planets> OnComparatorPlanetClick { get; set; }

    /// <summary>The colors of the drawing.</summary>
    [Parameter] public WesternAstrologyChartStyleOptions StyleOptions { get; set; } = new();

    [Parameter] public Dictionary<Aspects, Dictionary<Planets, int>> Orbits { get; set; }
        = OrbitBuilder.WithWesternDefaultOrbits().Build();

    /// <summary>
    /// The chart to be drawn. Its planets are drawn in their houses and signs, whichever zodiac the
    /// chart stands in.
    /// </summary>
    [EditorRequired][Parameter] public AstrologyChart Chart { get; set; } = null!;

    /// <summary>
    /// An optional second chart, for transits or for a second person. It has to stand in the same
    /// zodiac as <see cref="Chart"/>. When it has houses, its axes are drawn among its planets.
    /// </summary>
    [Parameter] public AstrologyChart? ComparatorChart { get; set; }

    /// <summary>Shows the aspects between the two charts instead of those within <see cref="Chart"/>.</summary>
    [Parameter] public bool ShowAspectsToOther { get; set; }

    /// <summary>
    /// Shows the aspects of the planets to the ascendant and the midheaven as well. Between two charts
    /// these are the axes of each chart with the planets of the other one. The orbit of the planet decides.
    /// </summary>
    [Parameter] public bool ShowAspectsToAxes { get; set; }

    protected override void OnParametersSet()
    {
        // Blazor sets the parameters in an arbitrary order and calls this method
        // afterwards. Everything derived belongs here and not in a setter.
        if (Chart is null) throw new InvalidOperationException($"{nameof(Chart)} is required.");

        // Both sets of planets are drawn on one wheel and the aspects between them are angles
        // between their longitudes. Two zodiacs would put them an ayanamsa apart and every aspect
        // would be wrong by that amount.
        if (ComparatorChart is not null && ComparatorChart.CalculationMode != Chart.CalculationMode)
        {
            throw new InvalidOperationException(
                $"{nameof(Chart)} was calculated as {Chart.CalculationMode} and "
                + $"{nameof(ComparatorChart)} as {ComparatorChart.CalculationMode}. Both charts have "
                + "to stand in the same zodiac, so build them with the same EphCalculationMode.");
        }

        _aspects = Chart.CalculateAspects(Orbits);
        _aspectsToOther = ComparatorChart is null
            ? null
            : Chart.AspectsBetween(ComparatorChart, Orbits);
    }

    /// <summary>The chart the shown aspects lead to, or null when they stay within <see cref="Chart"/>.</summary>
    private protected virtual AstrologyChart? _other => ShowAspectsToOther ? ComparatorChart : null;

    /// <summary>
    /// The name a planet or an axis has in the markup, so that pointing at it finds its aspects. One of
    /// the comparator chart only has a name while the aspects to it are shown, and an axis only while it
    /// can have aspects. Otherwise pointing at it would dim lines that have nothing to do with it.
    /// </summary>
    private protected string? _key(Enum item, bool ofComparator)
        => item is Cross axis && !(ShowAspectsToAxes && AxesWithAspects.Contains(axis)) ? null
            : !ofComparator ? $"{item}" : _other is null ? null : $"other-{item}";

    /// <summary>The names of the two ends of an aspect. See <see cref="_key"/>.</summary>
    private protected string _aspectKeys(Enum first, Enum second)
        => $"{_key(first, false)} {_key(second, _other is not null)}";

    private protected static double _longitudeOf(AstrologyChart chart, Enum item)
        => item is Cross axis ? chart.HousePositions!.Cross[axis] : chart.PositionOf((Planets)item).Longitude;

    /// <summary>
    /// The included aspects, each pair once. Both ends are planets, or one is an axis. The second one
    /// belongs to the comparator chart when <paramref name="toOther"/> is set. The nodes are always
    /// opposite, so their aspect says nothing.
    /// </summary>
    private protected IEnumerable<(Enum First, Enum Second, Aspects Aspect)> _aspectPairs(bool toOther)
    {
        var table = toOther ? _aspectsToOther ?? new() : _aspects;
        var done = new HashSet<Planets>();
        foreach (var (first, row) in table)
        {
            done.Add(first);
            foreach (var (second, aspect) in row)
            {
                if (aspect == Aspects.None || !IncludeAspects.Contains(aspect)) continue;
                if (!toOther && (done.Contains(second)
                    || (first, second) is (Planets.NorthNode, Planets.SouthNode) or (Planets.SouthNode, Planets.NorthNode))) continue;
                yield return (first, second, aspect);
            }
        }

        if (!ShowAspectsToAxes) yield break;
        var other = toOther ? ComparatorChart! : Chart;
        foreach (var axis in AxesWithAspects)
        {
            foreach (var (planet, aspect) in _aspectsTo(axis, other, Chart)) yield return (planet, axis, aspect);
            if (!toOther) continue;
            foreach (var (planet, aspect) in _aspectsTo(axis, Chart, other)) yield return (axis, planet, aspect);
        }
    }

    private IEnumerable<(Planets Planet, Aspects Aspect)> _aspectsTo(Cross axis, AstrologyChart ofAxis, AstrologyChart ofPlanets)
        => ofAxis.HousePositions is null
            ? []
            : ofPlanets.SupportedObjects.Select(planet => (planet, Aspect: ofPlanets.AspectBetween(planet, ofAxis, axis, Orbits)))
                .Where(found => found.Aspect != Aspects.None && IncludeAspects.Contains(found.Aspect));

    /// <summary>
    /// What the browser shows while the pointer rests on a planet. The symbol may stand beside its
    /// exact degree, so the degree is given here.
    /// </summary>
    private protected string _title(AstrologyChart chart, Planets planet)
        => _title($"{planet}", chart.PositionOf(planet).Longitude, chart.MotionOf(planet) == Motion.Retrograde ? " R" : "");

    /// <summary>The same for an axis. The house is one of <see cref="Chart"/>, as for the planets.</summary>
    private protected string _title(AstrologyChart chart, Cross axis) => _title(axis.ToName(), chart.HousePositions!.Cross[axis], "");

    private string _title(string name, double longitude, string retrograde)
    {
        var minutes = (int)(longitude % 30 * 60);
        var house = Chart.HousePositions is null
            ? ""
            : $", house {(int)AstrologyUtility.HouseOf(longitude, Chart.HousePositions.HouseCusps)}";
        return $"{name} {minutes / 60}°{minutes % 60:00}' {AstrologyUtility.ZodiacSignOf(longitude)}{retrograde}{house}";
    }

    private protected static string _shortName(Cross axis) => axis switch
    {
        Cross.Asc => "AC",
        Cross.Ic => "IC",
        Cross.Dc => "DC",
        _ => "MC"
    };

    /// <summary>
    /// The way along the zodiac from the first of two aspected planets to the second, on the shorter
    /// side. The arc of a conjunction follows it.
    /// </summary>
    private protected static (double From, double To) _shortArc(double first, double second)
        => AstrologyUtility.AngleDifference(second, first) >= 0 ? (first, second) : (second, first);

    private protected Task _clickPlanet(Planets planet, bool ofComparator)
        => ofComparator && OnComparatorPlanetClick.HasDelegate
            ? OnComparatorPlanetClick.InvokeAsync(planet)
            : OnClickCallback.InvokeAsync(planet);

    /// <summary>
    /// The hover colors for the rules in <c>_chartStyles.razor</c>. They stand on the svg of the chart
    /// and not in the rules, because a rule holds for the whole page and so for every other chart too.
    /// </summary>
    private protected string _hoverColors
        => $"--sharp-astrology-sign-hover-color: {StyleOptions.HoverColorSign}; "
           + $"--sharp-astrology-house-hover-color: {StyleOptions.HoverColorHouse}; "
           + $"--sharp-astrology-aspect-hover-color: {StyleOptions.HoverColorAspects}; "
           + $"--sharp-astrology-planet-hover-color: {StyleOptions.HoverColorPlanets};";

    private protected string _planetColor(bool ofComparator)
        => ofComparator ? StyleOptions.ColorComparatorPlanets : StyleOptions.ColorPlanets;

    private protected string _aspectColor(Aspects aspect) => StyleOptions.AspectsColorMap.GetValueOrDefault(aspect, "black");

    /// <summary>The color of a sign by its element. The signs repeat fire, earth, air and water.</summary>
    private protected string _signColor(Zodiac sign) => ((int)sign % 4) switch
    {
        0 => StyleOptions.ColorFireSign,
        1 => StyleOptions.ColorEarthSign,
        2 => StyleOptions.ColorAirSign,
        _ => StyleOptions.ColorWaterSign
    };

    /// <summary>
    /// Draws an aspect as a slim ellipse. It narrows to a point at both planets, so aspects that meet
    /// at one planet stay apart there.
    /// </summary>
    /// <param name="width">The ellipse covers as much area as a line of this width.</param>
    private protected RenderFragment _drawAspect((double X, double Y) from, (double X, double Y) to, double width,
        Enum first, Enum second, Aspects aspect) => builder =>
    {
        var (dx, dy) = (to.X - from.X, to.Y - from.Y);
        var (x, y) = (S((from.X + to.X) / 2), S((from.Y + to.Y) / 2));
        builder.OpenElement(0, "ellipse");
        builder.AddAttribute(1, "cx", x);
        builder.AddAttribute(2, "cy", y);
        builder.AddAttribute(3, "rx", S(Math.Sqrt(dx * dx + dy * dy) / 2));
        builder.AddAttribute(4, "ry", S(width * 2 / Math.PI));
        builder.AddAttribute(5, "transform", $"rotate({S(Math.Atan2(dy, dx) * 180 / Math.PI)} {x} {y})");
        builder.AddAttribute(6, "class", "aspect");
        builder.AddAttribute(7, "data-planets", _aspectKeys(first, second));
        builder.AddAttribute(8, "fill", _aspectColor(aspect));
        builder.AddAttribute(9, "fill-opacity", "0.7");
        builder.AddAttribute(10, "stroke", "none");
        builder.AddAttribute(11, "onclick", EventCallback.Factory.Create(this, () => OnClickCallback.InvokeAsync(aspect)));
        builder.CloseElement();
    };

    /// <summary>
    /// Draws an axis of the comparator chart. Its name stands among the planets of that chart and may
    /// give way to them, the marks show the exact degree.
    /// </summary>
    /// <remarks>A click reports nothing, because nobody could tell it from the axes of <see cref="Chart"/>.</remarks>
    private protected RenderFragment _otherAxis(Cross axis, (double X, double Y) name,
        params ((double X, double Y) From, (double X, double Y) To)[] marks) => builder =>
    {
        var color = _planetColor(true);
        builder.OpenElement(0, "g");
        builder.AddAttribute(1, "class", "comparator-axis");
        builder.AddAttribute(2, "data-planet", _key(axis, true));
        builder.AddAttribute(3, "stroke", color);
        builder.OpenElement(4, "title");
        builder.AddContent(5, _title(ComparatorChart!, axis));
        builder.CloseElement();
        builder.AddContent(6, _write(name, 0.055, _shortName(axis), color));
        foreach (var (from, to) in marks)
        {
            builder.OpenElement(7, "line");
            builder.AddAttribute(8, "x1", S(from.X));
            builder.AddAttribute(9, "y1", S(from.Y));
            builder.AddAttribute(10, "x2", S(to.X));
            builder.AddAttribute(11, "y2", S(to.Y));
            builder.AddAttribute(12, "stroke-width", "0.014");
            builder.CloseElement();
        }
        builder.CloseElement();
    };

    /// <summary>Writes a text with its middle at a point of the drawing.</summary>
    private protected static RenderFragment _write((double X, double Y) point, double size, string text, string color = "black") => builder =>
    {
        builder.OpenElement(0, "text");
        builder.AddAttribute(1, "x", S(point.X));
        builder.AddAttribute(2, "y", S(point.Y + size * 0.36));
        builder.AddAttribute(3, "style", _text(size, color));
        builder.AddContent(4, text);
        builder.CloseElement();
    };

    // The size is given in the units of the drawing. A percentage would follow the font size of the page.
    private protected static string _text(double size, string color)
        => $"font-size: {S(size)}px; font-family: Arial, sans-serif; letter-spacing: initial; text-anchor: middle; fill: {color}; stroke: none; cursor: default;";

    private protected static string S(double value) => value.ToString(CultureInfo.InvariantCulture);
}
