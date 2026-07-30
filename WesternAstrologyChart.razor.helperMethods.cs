using System.Globalization;
using SharpAstrology.Enums;
using SharpAstrology.Exceptions;

namespace SharpAstrology.BlazorComponents;

public partial class WesternAstrologyChart
{
    private string S(double value) => value.ToString(CultureInfo.InvariantCulture);

    private double _ringRotation(WesternChartWheelOptions ring)
    {
        var chartInConstellations = Chart.CalculationMode == EphCalculationMode.Sidereal;
        var ringInConstellations = ring == WesternChartWheelOptions.Constellations;

        if (chartInConstellations == ringInConstellations) return _zero;
        return chartInConstellations ? _zero + Chart.Ayanamsa : _zero - Chart.Ayanamsa;
    }

    private double _scaleRotation()
        => ShowOnInnerWheel is WesternChartWheelOptions.Signs or WesternChartWheelOptions.Constellations
            ? _ringRotation(ShowOnInnerWheel)
            : _zero;

    private (double x, double y) _getPoint(double angle, double d)
    {
        return (d * Math.Cos(Math.PI * (angle - _zero) / 180), -d * Math.Sin(Math.PI * (angle - _zero) / 180));
    }
    
    private string _getPointAsString(double angle, double d)
    {
        var x = d * Math.Cos(Math.PI*(angle)/180);
        var y = - d * Math.Sin(Math.PI*(angle)/180);

        return $"{S(x)} {S(y)}";
    }


    private string _getOffset(int index)
    {
        var houses = Chart.HousePositions ?? throw new HousesNotAvailableException();
        return S(_zero - houses.HouseCusps[(Houses)index]);
    }
}