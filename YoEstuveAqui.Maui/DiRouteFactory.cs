using Microsoft.Extensions.DependencyInjection;

namespace YoEstuveAqui.Maui;

/// <summary>
/// Permite que las rutas de Shell se resuelvan desde el contenedor de
/// dependencias (y por tanto con inyección por constructor).
/// </summary>
public sealed class DiRouteFactory<TPage> : RouteFactory where TPage : Page
{
    private readonly IServiceProvider _services;

    public DiRouteFactory(IServiceProvider services) => _services = services;

    public override Element GetOrCreate() => _services.GetRequiredService<TPage>();

    public override Element GetOrCreate(IServiceProvider services)
        => services.GetRequiredService<TPage>();
}
