namespace SharpAstrology.BlazorComponents;

/// <summary>The drawings <see cref="WesternChart"/> can choose from.</summary>
public enum WesternChartTypes
{
    /// <summary>The zodiac to scale around the wheel. The houses are as wide as they are in the sky.</summary>
    European,

    /// <summary>
    /// Twelve houses of the same width and no zodiac. Every cusp and every planet carries its degree
    /// and sign in writing.
    /// </summary>
    American,

    /// <summary>The zodiac to scale with the houses inside and the planets outside of it.</summary>
    French,

    /// <summary>
    /// The wheel of the Huber school. Large signs and the figure of the aspects fill it, and the house
    /// cusps are marked outside.
    /// </summary>
    Huber
}
