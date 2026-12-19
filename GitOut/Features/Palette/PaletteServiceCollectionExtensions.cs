using Microsoft.Extensions.DependencyInjection;

namespace GitOut.Features.Palette;

public static class PaletteServiceCollectionExtensions
{
    public static IServiceCollection AddPaletteFeature(this IServiceCollection services)
    {
        _ = services.AddScoped<IPaletteItemProvider, PagePaletteItemProvider>();
        _ = services.AddScoped<IPaletteItemProvider, RepositoryPaletteItemProvider>();
        _ = services.AddScoped<IPaletteItemProvider, ViewModelCommandPaletteItemProvider>();
        _ = services.AddScoped<CommandPaletteViewModel>();
        return services;
    }
}
