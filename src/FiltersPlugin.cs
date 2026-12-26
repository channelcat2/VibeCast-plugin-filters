namespace VibeCast.Filters;

/// <summary>Gives VibeCast its filters. Everything else about them, such as the menu during a film, VibeCast does itself.</summary>
public sealed class FiltersPlugin : IPlugin
{
    /// <summary>In the order of the menu.</summary>
    internal static VideoFilter[] Every => [new Crt(), .. Modern.All, .. Look1.All, new Anime()];

    public void Start(IPluginHost host)
    {
        ScreenParts.Load(host.Data);
        host.AddFilters(Every);
        host.AddSettings(() =>
        [
            new Option("Video filters", FilterMenu.Icon, "Subpixel layout", () => "The order of the colours in each pixel of your screen, used by the Picture tube filter. "
                + "Red, green, blue is right for most screens, QD-OLED ones too. LG's OLED televisions, and others with a panel from LG, are red, white, blue, green. A few monitors are blue, green, red. "
                + "With the correct layout, white lines have no coloured edges.")
            {
                Value = () => ScreenParts.All[ScreenParts.Chosen].Name, Choices = () => [.. ScreenParts.All.Select(a => a.Name)],
                At = () => ScreenParts.Chosen, Pick = ScreenParts.Choose,
            },
        ]);
    }

    public void Stop() { }
}
