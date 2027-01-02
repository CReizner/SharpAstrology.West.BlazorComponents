# SharpAstrology.West.BlazorComponents

This package provides useful Blazor components to display information of an AstrologyChart class from the SharpAstrology.Base package.

${\color{red}This \space package \space is \space still \space experimental. \space Interfaces \space can \space change \space before \space version \space 1.0.0.}$

## SharpAstrology Packages
| Package                                                                                                                | Description                                            | Licence  |
|:-----------------------------------------------------------------------------------------------------------------------|:-------------------------------------------------------|:--------:|
| [SharpAstrology.Base](https://github.com/CReizner/SharpAstrology.Base)                                                 | Base library                                           |   MIT    |
| [SharpAstrology.SwissEph](https://github.com/CReizner/SharpAstrology.SwissEph)                                         | Ephemerides package based on SwissEphNet               | AGPL-3.0 |
| [SharpAstrology.Symbols.BlazorComponents](https://github.com/CReizner/SharpAstrology.Symbols.BlazorComponents)         | Astrological symbols as Blazor components              |   MIT    |
| [SharpAstrology.HumanDesign](https://github.com/CReizner/SharpAstrology.HumanDesign)                                   | Extensions for the Human Design system                 |   MIT    |
| [SharpAstrology.HumanDesign.BlazorComponents](https://github.com/CReizner/SharpAstrology.HumanDesign.BlazorComponents) | Human Design charts as Blazor components               |   MIT    |
| [SharpAstrology.Vedic](https://github.com/CReizner/SharpAstrology.Vedic)                                               | Extensions for Vedic astrology systems                 |   MIT    |
| [SharpAstrology.Vedic.BlazorComponents](https://github.com/CReizner/SharpAstrology.Vedic.BlazorComponents)             | Vedic astrology charts as Blazor components            |   MIT    |
| [SharpAstrology.West](https://github.com/CReizner/SharpAstrology.West)                                                 | Extensions for western astrology systems               |   MIT    |
| [SharpAstrology.West.BlazorComponents](https://github.com/CReizner/SharpAstrology.West.BlazorComponents)               | Western astrology charts as Blazor components          |   MIT    |
| [SharpAstrology.WebApp](https://github.com/CReizner/SharpAstrology.WebApp)                                             | Blazor Server app built on the SharpAstrology packages | AGPL-3.0 |

# Install
```dotnet add package SharpAstrology.West.BlazorComponents```

This package depends on SharpAstrology.West. Here is the dependency graph.

```mermaid
flowchart LR
    west[SharpAstrology.West]-->base[SharpAstrology.Base]
    comp[SharpAstrology.West.BlazorComponents]-->west
    west-.->|optional|eph[SharpAstrology.SwissEph]
    eph-->base
```

# Examples
## Setup
All examples use the [SharpAstrology.SwissEph](https://github.com/CReizner/SharpAstrology.SwissEph) package.

```dotnet add package SharpAstrology.SwissEph```

Create a Blazor project with interactive server components. Inject The SwissEphemeridesService.

Update the **program.cs** file. 
```razor
...
using SharpAstrology.Ephemerides;

...

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddSingleton<SwissEphemeridesService>();
...
```

## How can I display a basic chart in Blazor?
```razor
@using SharpAstrology.DataModels
@using SharpAstrology.Ephemerides
@using SharpAstrology.BlazorComponents
@rendermode InteractiveServer

<PageTitle>Astrology Chart Example</PageTitle>

<div style="display: flex; width: 1100px; align-items: center; flex-direction: row; justify-content: space-between">
    <div>
        <h2 style="text-align: center">Chart with location information</h2>
        <WesternAstrologyChart Height="500" Width="500"
                               Chart="chartWithLocation"/>
    </div>
    <div>
        <h2 style="text-align: center">Chart without location information</h2>
        <WesternAstrologyChart Height="500" Width="500"
                               Chart="chartWithoutLocation"/>
    </div>
</div>

@code
{
    [Inject] SwissEphemeridesService EphService { get; set; }
    private AstrologyChart chartWithLocation;
    private AstrologyChart chartWithoutLocation;
    
    protected override void OnInitialized()
    {
        using var eph = EphService.CreateContext();
        chartWithLocation = new AstrologyChart(new DateTime(1988, 9, 4, 1, 15, 0, DateTimeKind.Utc), eph, 51.0, 11.0);
        chartWithoutLocation = new AstrologyChart(new DateTime(1988, 9, 4, 1, 15, 0, DateTimeKind.Utc), eph);
    }
}
```
![Basic Charts](.github_assets/astrology_chart_basic.png)

## Can I specify the orbits to be usedß
```razor
@using SharpAstrology.DataModels
@using SharpAstrology.Ephemerides
@using SharpAstrology.BlazorComponents
@using SharpAstrology.Enums
@using SharpAstrology.Utility
@rendermode InteractiveServer

<PageTitle>Astrology Chart Example</PageTitle>

<div style="display: flex; width: 650px; align-items: center; justify-content: center">
         <WesternAstrologyChart Height="600" Width="600"
                                Chart="chart"
                                ShowOnInnerWheel="WesternChartWheelOptions.Signs"
                                Orbits="orbits" />
</div>

@code
{
    [Inject] SwissEphemeridesService EphService { get; set; }
    private AstrologyChart chart;
    private Dictionary<Aspects, Dictionary<Planets, int>> orbits = OrbitBuilder
        .WithWesternDefaultOrbits()
        .SetRules(Aspects.Square, new Dictionary<Planets, int>(){ { Planets.Sun, 1}, { Planets.Jupiter, 1}})
        .Build();
    
    protected override void OnInitialized()
    {
        using var eph = EphService.CreateContext();
        chart = new AstrologyChart(new DateTime(1988, 9, 4, 1, 15, 0, DateTimeKind.Utc), eph, 51.0, 11.0);
    }
}
```
![Chart with defined orbits](.github_assets/astrology_chart_orbits.png)

## Which chart types are there?
`WesternChart` draws the same chart in four common styles. `Type` chooses one, and the other parameters stay the same.

```razor
<WesternChart Chart="chart" Type="WesternChartTypes.American"/>
```

| Type | Drawing | Component |
|:--|:--|:--|
| `European` | The zodiac to scale around the wheel, with houses of different widths | `WesternAstrologyChart` |
| `American` | Twelve houses of the same width, with degree and sign written at every cusp and planet | `WesternAmericanChart` |
| `French` | The zodiac to scale, with the houses inside and the planets outside of it | `WesternFrenchChart` |
| `Huber` | Large signs and the figure of the aspects, with the cusps marked outside. Meant for houses of Koch | `WesternHuberChart` |

Every type takes a `ComparatorChart`, for transits or for a second person. `European` draws it in the ring that is set
to `WesternChartWheelOptions.Comparator`. The other types draw it in a ring of its own whenever there is one.
`ShowAspectsToOther` shows the aspects between the two charts.

A second chart that was calculated for a place has a cross of its own. `AC`, `MC`, `DC` and `IC` then stand among its
planets and in their color. Strong marks show the exact degrees, and in `American` they are written. A chart without a
place, such as a transit, has no cross. A click on this cross reports nothing.

`ShowAspectsToAxes` adds the aspects of the planets to the ascendant and the midheaven. Between two charts these are the
axes of each chart with the planets of the other one. An axis has no orbit, so the one of the planet decides. The
descendant and the IC are always opposite, and their aspects would only repeat the others.

## Can I change the colors?
`StyleOptions` takes a `WesternAstrologyChartStyleOptions` and works for every type. It holds the colors of the planets of
both charts, of the signs per element, of the aspects, and the colors an element takes while the pointer rests on it.

```razor
<WesternChart Chart="chart" ComparatorChart="chartComparator"
              ShowOnOuterWheel="WesternChartWheelOptions.Comparator" StyleOptions="options"/>

@code
{
    private WesternAstrologyChartStyleOptions options = new()
    {
        ColorPlanets = "#1565c0",
        ColorComparatorPlanets = "#d81b60"
    };
}
```

## How do I know which planet was clicked?
`OnClickCallback` reports planets, signs, houses, axes and aspects. Set `OnComparatorPlanetClick` to get the planets of the
second chart separately. Without it `OnClickCallback` reports them too, and nothing tells the two charts apart.

The markup names the planets as well, so a page can style them. `data-planet` holds the name of a planet, for example
`Sun`. While `ShowAspectsToOther` is set, the planets of the second chart carry one too, for example `other-Sun`.
`data-planets` holds the two names an aspect connects. With `ShowAspectsToAxes` the ascendant and the midheaven are named
in the same way, as `Asc` and `Mc`.

## Where does the wheel draw the planets?
In the house and in the sign they stand in. The ticks on the scale mark the exact degrees. A symbol
moves away from its tick when it would otherwise cover another symbol or a house line. It leaves its
sign, and in the last resort its house, only when there is no room for all symbols. Point at a planet
to see its degree, sign and house. Its own aspects stay visible meanwhile, and all others fade.
The axes of a `European` wheel tell theirs in the same way.

## Which zodiac does the wheel use?
Both, and the chart decides which one needs no turning. The planets always follow the
longitudes of the chart. `ShowOnInnerWheel` and `ShowOnOuterWheel` decide which zodiac a ring shows,
and a ring that is not the zodiac of the chart is turned by the ayanamsa.

```razor
<WesternAstrologyChart Chart="chart"
                       ShowOnInnerWheel="WesternChartWheelOptions.Signs"
                       ShowOnOuterWheel="WesternChartWheelOptions.Constellations"/>
```

A comparator chart has to stand in the same zodiac as the chart. Both sets of planets are drawn on
one wheel and the aspects between them are angles between their longitudes, so a mismatch would be
wrong by an ayanamsa. The component checks this and throws.

## How can I display a chart with transits?
```razor
@using SharpAstrology.DataModels
@using SharpAstrology.Enums
@using SharpAstrology.Ephemerides
@using SharpAstrology.BlazorComponents
@rendermode InteractiveServer

<PageTitle>Astrology Transit Chart Example</PageTitle>

<div style="display: flex; height: 850px; width: 850px; align-items: center; justify-content: center;">
    <WesternAstrologyChart Height="800" Width="800"
                           Chart="chart"
                           ComparatorChart="transits"
                           ShowOnOuterWheel="WesternChartWheelOptions.Comparator"
                           IncludeAspects="[Aspects.Conjunction, Aspects.Opposition, Aspects.Sextile, Aspects.Square, Aspects.Trine, Aspects.Quincunx]"
                           OnClickCallback="(x)=>Console.WriteLine(x)"/>
</div>

@code
{
    [Inject] SwissEphemeridesService EphService { get; set; }
    private AstrologyChart chart;
    private AstrologyChart transits;
    
    protected override void OnInitialized()
    {
        using var eph = EphService.CreateContext();
        chart = new AstrologyChart(new DateTime(1988, 9, 4, 1, 15, 0, DateTimeKind.Utc), eph, 51.0, 11.0);
        transits = new AstrologyChart(DateTime.UtcNow, eph);
    }
}
```
![Astro Chart Example](.github_assets/astro_chart_with_transits.png)

## Can I create a combine chart with another person with aspects to each other?
```razor
@using SharpAstrology.DataModels
@using SharpAstrology.Ephemerides
@using SharpAstrology.BlazorComponents
@rendermode InteractiveServer

<PageTitle>Astrology Chart Example</PageTitle>

<div style="display: flex; width: 650px; align-items: center; justify-content: center">
         <WesternAstrologyChart Height="600" Width="600"
                                Chart="chart"
                                ComparatorChart="chartComparator"
                                ShowOnInnerWheel="WesternChartWheelOptions.Comparator"
                                ShowOnOuterWheel="WesternChartWheelOptions.Signs"
                                ShowAspectsToOther="true"/>
</div>

@code
{
    [Inject] SwissEphemeridesService EphService { get; set; }
    private AstrologyChart chart;
    private AstrologyChart chartComparator;
    
    protected override void OnInitialized()
    {
        using var eph = EphService.CreateContext();
        chart = new AstrologyChart(new DateTime(1988, 9, 4, 1, 15, 0, DateTimeKind.Utc), eph, 51.0, 11.0);
        chartComparator = new AstrologyChart(new DateTime(1990, 2, 6, 22, 50, 0, DateTimeKind.Utc), eph, 48.0, 8.0);
    }
}
```
![Combine Chart](.github_assets/astrology_chart_combine.png)

