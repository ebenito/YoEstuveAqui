using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Storage;
using YoEstuveAqui.Maui.Data;
using YoEstuveAqui.Maui.Services;
using YoEstuveAqui.Maui.ViewModels;
using YoEstuveAqui.Maui.Views;

namespace YoEstuveAqui.Maui;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // Datos: SQLite en el directorio privado de la app.
        var rutaBaseDatos = Path.Combine(FileSystem.AppDataDirectory, "geofotos.db3");

        builder.Services.AddDbContextFactory<PhotoDbContext>(options =>
            options.UseSqlite($"Data Source={rutaBaseDatos}"));

        builder.Services.AddSingleton<IPhotoRepository, PhotoRepository>();
        builder.Services.AddSingleton<IExifService, ExifService>();
        builder.Services.AddSingleton<IPhotoLibraryService, PhotoLibraryService>();
        builder.Services.AddSingleton<IFolderPicker>(FolderPicker.Default);

        builder.Services.AddTransient<MainViewModel>();
        builder.Services.AddTransient<MapViewModel>();
        builder.Services.AddTransient<FotoViewModel>();

        builder.Services.AddTransient<MainPage>();
        builder.Services.AddTransient<MapPage>();
        builder.Services.AddTransient<FotoPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
