using SharpAstrology.DataModels;
using SharpAstrology.Enums;
using SharpAstrology.Utility;

namespace SharpAstrology.BlazorComponents;

/// <summary>
/// Decides where the planet symbols of one ring are drawn. A reader has to see at a glance in which
/// house and in which sign a planet stands, so a symbol moves away from its exact degree when that
/// keeps it clear of the other symbols, of the house lines and on its own side of a sign border.
/// </summary>
internal static class SymbolPlacement
{
    /// <summary>Width and height of a symbol, as set in <c>_planet.razor</c>.</summary>
    private const double SymbolSize = 0.08;

    /// <summary>The free space between two symbols.</summary>
    private const double Clearance = 0.006;

    /// <summary>The degrees behind a house line that the number of the house takes up.</summary>
    private const double NumberWidth = 5;

    /// <summary>The degrees between the centre of a symbol and the border of a sign.</summary>
    private const double SignMargin = 1;

    /// <summary>
    /// The outlines of the symbols as discs around the centre, in symbol widths and with y pointing
    /// down. They are measured from the drawings in <c>PlanetSymbol.razor</c> and have to follow
    /// when a drawing changes there. An unknown object counts as a full disc.
    /// </summary>
    private static readonly Dictionary<Planets, (double X, double Y, double R)[]> Outlines = new()
    {
        [Planets.Sun] = [(0, 0, 0.51)],
        [Planets.Moon] = [(-0.01, 0, 0.46)],
        [Planets.Mercury] = [(0, 0.38, 0.24), (-0.01, 0, 0.24), (0.21, -0.26, 0.25), (-0.2, -0.28, 0.23)],
        [Planets.Venus] = [(-0.07, -0.3, 0.24), (-0.14, 0.09, 0.23), (0.1, -0.23, 0.24), (0.11, 0.33, 0.25)],
        [Planets.Mars] = [(-0.25, -0.01, 0.29), (0.26, -0.26, 0.35), (0.01, 0.2, 0.29), (-0.27, 0.31, 0.29)],
        [Planets.Jupiter] = [(-0.25, 0.17, 0.27), (0.25, 0.29, 0.28), (0.07, -0.16, 0.26), (-0.2, -0.36, 0.19)],
        [Planets.Saturn] = [(-0.07, 0.1, 0.21), (0.17, 0.34, 0.22), (-0.1, -0.3, 0.21), (0.16, 0.02, 0.21)],
        [Planets.Uranus] = [(-0.18, 0.16, 0.23), (0.19, 0.17, 0.23), (-0.01, 0.39, 0.23), (0, -0.24, 0.34)],
        [Planets.Neptune] = [(0, -0.1, 0.25), (0.31, -0.29, 0.23), (0, 0.3, 0.21), (-0.21, -0.36, 0.27)],
        [Planets.Pluto] = [(-0.2, -0.23, 0.28), (-0.07, 0.28, 0.28), (0.12, -0.3, 0.21), (0.21, 0.01, 0.21)],
        [Planets.NorthNode] = [(-0.21, 0.3, 0.21), (0.22, 0.29, 0.22), (-0.14, -0.08, 0.22), (0.13, -0.1, 0.22)],
        [Planets.SouthNode] = [(0.13, 0.09, 0.22), (-0.21, -0.29, 0.21), (-0.15, 0.08, 0.22), (0.2, -0.29, 0.21)],
        [Planets.Chiron] = [(-0.03, -0.17, 0.17), (-0.1, 0.26, 0.26), (-0.02, -0.4, 0.16), (-0.08, 0.17, 0.25)],
        [Planets.Earth] = [(0, 0, 0.51)]
    };

    /// <summary>The two letters of an axis, as <c>WesternChartBase._otherAxis</c> writes them.</summary>
    private static readonly (double X, double Y, double R)[] AxisOutline = [(-0.25, 0, 0.32), (0.25, 0, 0.32)];

    private static readonly (double X, double Y, double R)[] UnknownOutline = [(0, 0, 0.71)];
    private static readonly (double X, double Y, double R) RetrogradeMarker = (0.43, 0.44, 0.21);

    /// <summary>
    /// What a house asks of its symbols, from the full distance to the last resort. A crowded house
    /// goes down step by step. <c>Line</c> is the share of the distance to the house lines that is
    /// kept, <c>Number</c> keeps the house number free and <c>Sign</c> the sign border.
    /// </summary>
    private static readonly (double Line, bool Number, bool Sign, bool House)[] Demands =
    [
        (1, true, true, true), (1, false, true, true), (0.75, false, true, true), (0.5, false, true, true),
        (0.25, false, true, true), (0.25, false, false, true), (0, false, false, false)
    ];

    private sealed class Symbol
    {
        /// <summary>A planet or an axis.</summary>
        public required Enum Object { get; init; }
        public required double Longitude { get; init; }
        public required (double X, double Y, double R)[] Outline { get; init; }
        public required int House { get; init; }
        public double ToHouseStart { get; init; }
        public double ToHouseEnd { get; init; }
        public double ToSignStart { get; init; }
        public bool OnSecondTrack { get; set; }
        public double Degree { get; set; }
    }

    /// <param name="chart">The chart whose planets are placed.</param>
    /// <param name="houses">The houses drawn in the ring, or null.</param>
    /// <param name="zero">The longitude on the right edge of the picture.</param>
    /// <param name="signStart">The longitude at which the drawn zodiac begins.</param>
    /// <param name="firstTrack">The radius a planet uses when it has enough room.</param>
    /// <param name="secondTrack">The radius its neighbour moves to when they are too close.</param>
    /// <param name="numberRadius">The radius of the house numbers, or null when the ring has none.</param>
    /// <param name="withAxes">Places the four axes of the chart among its planets, when it has houses.</param>
    public static Dictionary<Enum, (double Degree, double Radius)> Place(AstrologyChart chart,
        HousePosition? houses, double zero, double signStart, double firstTrack, double secondTrack,
        double? numberRadius = null, bool withAxes = false)
    {
        double Radius(Symbol s) => s.OnSecondTrack ? secondTrack : firstTrack;

        var symbols = _symbols(chart, houses, signStart, withAxes);
        if (symbols.Length == 0) return new();

        var close = new bool[symbols.Length + 1];
        for (var i = 1; i < symbols.Length; i++)
            close[i] = symbols[i].Longitude - symbols[i - 1].Longitude
                < _gap(symbols[i - 1], firstTrack, symbols[i], firstTrack, zero, 15);

        // Close neighbours alternate between the tracks. Which track a group begins with decides
        // how well it fits between its borders, so both ways are tried and the better one is kept.
        var best = (Crowding: double.PositiveInfinity, Placement: new Dictionary<Enum, (double, double)>());
        foreach (var beginOnSecond in new[] { false, true })
        {
            for (var i = 0; i < symbols.Length; i++)
                symbols[i].OnSecondTrack = close[i] ? !symbols[i - 1].OnSecondTrack : beginOnSecond && close[i + 1];

            // The gaps are measured for the directions within 15 degrees of a pair. In a very crowded
            // ring a symbol may travel further, and then the gaps for all directions take over.
            var crowding = 0.0;
            foreach (var window in new[] { 15, 180 })
            {
                var gaps = new double[symbols.Length, 4];
                for (var i = 0; i < symbols.Length; i++)
                for (var back = 1; back <= 3 && back <= i; back++)
                    gaps[i, back] = _gap(symbols[i - back], Radius(symbols[i - back]), symbols[i], Radius(symbols[i]), zero, window);

                crowding = _spread(symbols, gaps, Radius, zero, numberRadius);

                var collision = Enumerable.Range(0, symbols.Length).Any(i => Enumerable.Range(0, i).Any(j =>
                    _collide(symbols[i], Radius(symbols[i]), symbols[i].Degree - zero, symbols[j], Radius(symbols[j]), symbols[j].Degree - zero)));
                if (!collision) break;
            }

            if (crowding >= best.Crowding) continue;
            best = (crowding, symbols.ToDictionary(s => s.Object, s => ((s.Degree % 360 + 360) % 360, Radius(s))));
            if (crowding == 0) break;
        }
        return best.Placement;
    }

    /// <summary>The symbols in the order of the zodiac, starting behind the widest gap of the ring.</summary>
    private static Symbol[] _symbols(AstrologyChart chart, HousePosition? houses, double signStart, bool withAxes)
    {
        static double Forward(double from, double to) => ((to - from) % 360 + 360) % 360;

        var axes = withAxes && chart.HousePositions is { } own
            ? WesternChartBase.Axes.Select(axis => (Object: (Enum)axis, Longitude: own.Cross[axis]))
            : [];
        var objects = chart.SupportedObjects.Select(p => (Object: (Enum)p, chart.PositionOf(p).Longitude))
            .Concat(axes).OrderBy(o => o.Longitude).ToArray();
        var n = objects.Length;
        if (n == 0) return [];
        double Longitude(int i) => objects[i % n].Longitude + i / n * 360;
        var start = Enumerable.Range(1, n).MaxBy(i => Longitude(i) - Longitude(i - 1));

        return Enumerable.Range(start, n).Select(i =>
        {
            var item = objects[i % n].Object;
            var longitude = Longitude(i);
            var retrograde = item is Planets and not (Planets.NorthNode or Planets.SouthNode) && chart.MotionOf((Planets)item) == Motion.Retrograde;
            var outline = item is Planets planet ? Outlines.GetValueOrDefault(planet, UnknownOutline) : AxisOutline;

            var cusps = houses?.HouseCusps;
            double Cusp(int house) => cusps![(Houses)(house % 12 + 1)];
            var house = cusps is null ? -1 : (int)AstrologyUtility.HouseOf(longitude % 360, cusps) - 1;

            return new Symbol
            {
                Object = item, Longitude = longitude, Degree = longitude, House = house,
                Outline = retrograde ? [.. outline, RetrogradeMarker] : outline,
                ToHouseStart = house < 0 ? double.PositiveInfinity : Forward(Cusp(house), longitude),
                ToHouseEnd = house < 0 ? double.PositiveInfinity : Forward(longitude, Cusp(house + 1)),
                ToSignStart = Forward(signStart, longitude) % 30
            };
        }).ToArray();
    }

    /// <summary>
    /// Moves the symbols apart until every gap holds. The first pass keeps each symbol as close to
    /// its longitude as the predecessors allow, the second one as the successors allow. Both results
    /// keep all gaps and borders, so their mean does too, and it moves nobody one-sidedly.
    /// </summary>
    /// <returns>How much the houses had to give way, 0 when every demand is met.</returns>
    private static double _spread(Symbol[] symbols, double[,] gaps, Func<Symbol, double> radius, double zero, double? numberRadius)
    {
        var n = symbols.Length;
        var level = new int[13]; // per house, the first one is for a chart without houses
        var (low, high, earliest, latest) = (new double[n], new double[n], new double[n], new double[n]);

        // The ring closes, so the group may not grow into itself behind the widest gap.
        var middleOfWidestGap = (symbols[0].Longitude + 360 - symbols[n - 1].Longitude) / 2 - gaps.Cast<double>().Max() / 2;

        while (true)
        {
            var crowded = -1;
            for (var i = 0; i < n; i++)
            {
                (low[i], high[i]) = _range(symbols[i], Demands[level[symbols[i].House + 1]], radius(symbols[i]), zero, numberRadius);
                low[i] = Math.Max(low[i], symbols[0].Longitude - middleOfWidestGap);
                high[i] = Math.Min(high[i], symbols[n - 1].Longitude + middleOfWidestGap);
                earliest[i] = low[i];
                for (var back = 1; back <= 3 && back <= i; back++)
                    earliest[i] = Math.Max(earliest[i], earliest[i - back] + gaps[i, back]);
                if (earliest[i] <= high[i] + 1e-9) continue;
                crowded = i;
                break;
            }
            if (crowded < 0) break;

            // The house of the symbol without room gives way first, then the crowd that pushes it.
            while (crowded >= 0 && level[symbols[crowded].House + 1] == Demands.Length - 1) crowded--;
            if (crowded < 0) break;
            level[symbols[crowded].House + 1]++;
        }

        for (var i = n - 1; i >= 0; i--)
        {
            latest[i] = Math.Max(high[i], earliest[i]);
            for (var next = 1; next <= 3 && i + next < n; next++)
                latest[i] = Math.Min(latest[i], latest[i + next] - gaps[i + next, next]);
        }

        var (left, right) = (new double[n], new double[n]);
        for (var i = 0; i < n; i++)
        {
            left[i] = Math.Max(low[i], symbols[i].Longitude);
            for (var back = 1; back <= 3 && back <= i; back++)
                left[i] = Math.Max(left[i], left[i - back] + gaps[i, back]);
            left[i] = Math.Min(left[i], latest[i]);
        }
        for (var i = n - 1; i >= 0; i--)
        {
            right[i] = Math.Min(high[i], symbols[i].Longitude);
            for (var next = 1; next <= 3 && i + next < n; next++)
                right[i] = Math.Min(right[i], right[i + next] - gaps[i + next, next]);
            right[i] = Math.Max(right[i], earliest[i]);
        }
        for (var i = 0; i < n; i++) symbols[i].Degree = (left[i] + right[i]) / 2;

        // The last steps cost the sign and the house, they weigh more than any number of tight lines.
        return level.Sum(l => Math.Pow(4, l) - 1);
    }

    /// <summary>The degrees at which a symbol may stand under the given demands.</summary>
    private static (double Low, double High) _range(Symbol symbol, (double Line, bool Number, bool Sign, bool House) demand,
        double radius, double zero, double? numberRadius)
    {
        if (!demand.House) return (double.NegativeInfinity, double.PositiveInfinity);

        var low = symbol.Longitude - symbol.ToHouseStart;
        var high = symbol.Longitude + symbol.ToHouseEnd;
        if (double.IsFinite(low))
        {
            var numberInTheWay = demand.Number && numberRadius is { } number && Math.Abs(number - radius) < SymbolSize / 2;
            var start = numberInTheWay ? NumberWidth : 0;
            low += start + demand.Line * _lineGap(symbol, radius, low + start - zero, 1);
            high -= demand.Line * _lineGap(symbol, radius, high - zero, -1);
        }

        if (demand.Sign)
        {
            low = Math.Max(low, symbol.Longitude - symbol.ToSignStart + Math.Min(SignMargin, symbol.ToSignStart));
            high = Math.Min(high, symbol.Longitude + 30 - symbol.ToSignStart - Math.Min(SignMargin, 30 - symbol.ToSignStart));
        }
        return (low, high);
    }

    /// <summary>
    /// The angle a symbol needs to stand clear of a house line. The side is 1 behind the line and
    /// -1 in front of it, seen in the direction of the zodiac.
    /// </summary>
    private static double _lineGap(Symbol symbol, double radius, double line, int side)
    {
        const double step = 0.25;
        var (sin, cos) = Math.SinCos(line * Math.PI / 180);
        for (var gap = 10.0; gap > 0; gap -= step)
        {
            // The distance from the line. It is the y coordinate after the line was turned to 0 degrees.
            var centre = radius * Math.Sin(gap * Math.PI / 180) / SymbolSize;
            foreach (var disc in symbol.Outline)
                if (centre - side * (disc.X * sin + disc.Y * cos) < disc.R + Clearance / SymbolSize) return gap + step;
        }
        return 0;
    }

    /// <summary>The smallest angle from which on two symbols stay clear of each other.</summary>
    private static double _gap(Symbol a, double radiusA, Symbol b, double radiusB, double zero, int window)
    {
        const double step = 0.25;
        var middle = (a.Longitude + b.Longitude) / 2 - zero;
        for (var gap = 14.0; gap > 0; gap -= step)
        for (var turn = -window; turn <= window; turn += 5)
            if (_collide(a, radiusA, middle + turn - gap / 2, b, radiusB, middle + turn + gap / 2)) return gap + step;
        return 0;
    }

    private static bool _collide(Symbol a, double radiusA, double angleA, Symbol b, double radiusB, double angleB)
    {
        var (sinA, cosA) = Math.SinCos(angleA * Math.PI / 180);
        var (sinB, cosB) = Math.SinCos(angleB * Math.PI / 180);
        var dx = (radiusA * cosA - radiusB * cosB) / SymbolSize;
        var dy = (radiusB * sinB - radiusA * sinA) / SymbolSize;
        foreach (var p in a.Outline)
        foreach (var q in b.Outline)
        {
            var (x, y, r) = (dx + p.X - q.X, dy + p.Y - q.Y, p.R + q.R + Clearance / SymbolSize);
            if (x * x + y * y < r * r) return true;
        }
        return false;
    }
}
