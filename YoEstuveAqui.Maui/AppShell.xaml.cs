using Microsoft.Extensions.DependencyInjection;
using YoEstuveAqui.Maui.Views;

namespace YoEstuveAqui.Maui;

public partial class AppShell : Shell
{
    public AppShell(IServiceProvider services)
    {
        InitializeComponent();

        // La página raíz se crea desde el contenedor de dependencias para que
        // reciba su ViewModel por constructor.
        var content = new ShellContent
        {
            Title = "Fotos",
            Route = "fotos",
            ContentTemplate = new DataTemplate(() => services.GetRequiredService<MainPage>())
        };

        Items.Add(new ShellItem
        {
            Title = "Fotos",
            Items =
            {
                new ShellSection
                {
                    Items = { content }
                }
            }
        });

        Routing.RegisterRoute("mapa", new DiRouteFactory<MapPage>(services));
        Routing.RegisterRoute("foto", new DiRouteFactory<FotoPage>(services));
    }
}
