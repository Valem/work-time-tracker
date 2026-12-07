namespace Wtt.App.Windowing;

/// <summary>The window's outer bounds in its normal state, in screen pixels, and whether it was maximized.</summary>
internal sealed record WindowPlacement(Rectangle Normal, bool Maximized)
{
    /// <summary>
    /// Where a saved placement opens on the screens attached now: as saved where it meets a screen's working area,
    /// otherwise at its size, as far as the primary screen holds it, wholly visible in the middle of that screen.
    /// </summary>
    public WindowPlacement OnScreens(IReadOnlyList<Rectangle> workingAreas, Rectangle primary)
    {
        if (workingAreas.Any(area => area.IntersectsWith(Normal)))
        {
            return this;
        }

        var size = new Size(Math.Min(Normal.Width, primary.Width), Math.Min(Normal.Height, primary.Height));
        return this with { Normal = new Rectangle(Centred(size, primary), size) };
    }

    public static Point Centred(Size size, Rectangle area) =>
        new(area.X + ((area.Width - size.Width) / 2), area.Y + ((area.Height - size.Height) / 2));
}

/// <summary>The window's placement kept between starts.</summary>
internal interface IWindowPlacements
{
    /// <summary>None where nothing is kept yet; none, with the reason in the error log, where it cannot be used.</summary>
    WindowPlacement? Read();

    void Save(WindowPlacement placement);
}
