namespace VibeCast.Filters;

/// <summary>Gives VibeCast its filters. Everything else about them, such as the menu during a film, VibeCast does itself.</summary>
public sealed class FiltersPlugin : IPlugin
{
    public void Start(IPluginHost host) => host.AddFilters([new Crt(), .. Look1.All]);
    public void Stop() { }
}
