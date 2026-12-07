using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YoEstuveAqui.Maui.Data;
using YoEstuveAqui.Maui.Models;
using YoEstuveAqui.Maui.Services;

namespace YoEstuveAqui.Maui.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private const int LadoMiniatura = 320;

    private readonly IPhotoRepository _repositorio;
    private readonly IPhotoLibraryService _galeria;

    public MainViewModel(IPhotoRepository repositorio, IPhotoLibraryService galeria)
    {
        _repositorio = repositorio;
        _galeria = galeria;
    }

    public ObservableCollection<FotoItemViewModel> Fotos { get; } = new();

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial string? Estado { get; set; }

    [RelayCommand]
    public async Task CargarAsync()
    {
        IsBusy = true;
        try
        {
            var fotos = await _repositorio.GetAllAsync();

            Fotos.Clear();
            foreach (var foto in fotos)
            {
                var item = new FotoItemViewModel(foto);

                if (!string.IsNullOrEmpty(foto.Identificador))
                {
                    var miniatura = await _galeria.GetThumbnailAsync(foto.Identificador, LadoMiniatura);
                    if (miniatura is not null)
                        item.Miniatura = ImageSource.FromStream(() => new MemoryStream(miniatura));
                }

                Fotos.Add(item);
            }

            Estado = Fotos.Count == 0
                ? "Aún no hay fotos geolocalizadas. Pulse «Buscar fotos» para revisar la galería."
                : $"{Fotos.Count} foto(s) geolocalizada(s).";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task BuscarFotosAsync()
    {
        var continuar = await Shell.Current.DisplayAlertAsync(
            "Buscar fotos",
            "Se revisará la galería del dispositivo y se añadirán las fotos que tengan " +
            "coordenadas GPS. La primera vez puede tardar un poco.",
            "Continuar",
            "Cancelar");

        if (!continuar)
            return;

        IsBusy = true;
        try
        {
            if (!await _galeria.RequestPermissionAsync())
            {
                Estado = "No hay permiso para acceder a la galería. Actívelo en los ajustes del sistema.";
                return;
            }

            Estado = "Revisando la galería…";

            var progreso = new Progress<int>(revisadas =>
                Estado = $"Revisando la galería… {revisadas} foto(s).");

            var resultado = await _galeria.ScanAsync(progreso);

            // Comparamos por identificador, no por nombre: dos carpetas pueden
            // tener archivos con el mismo nombre.
            var existentes = await _repositorio.GetAllAsync();

            var identificadores = existentes
                .Where(f => !string.IsNullOrEmpty(f.Identificador))
                .Select(f => f.Identificador!)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var porNombre = existentes
                .GroupBy(f => f.NombreFoto, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            var nuevas = new List<GeoFoto>();
            var adoptadas = new List<GeoFoto>();

            foreach (var foto in resultado.Fotos)
            {
                // Añadir al conjunto también descarta duplicados dentro del
                // propio escaneo (por ejemplo, si una carpeta se recorre dos veces).
                if (!identificadores.Add(foto.Identificador))
                    continue;

                // Las filas creadas con el selector de archivos solo guardaban
                // el nombre (la migración copió ese nombre como identificador).
                // Si el escaneo encuentra la misma foto, se le asigna su ruta
                // real en lugar de crear un duplicado.
                if (porNombre.TryGetValue(foto.Nombre, out var antigua)
                    && string.Equals(antigua.Identificador, antigua.NombreFoto, StringComparison.OrdinalIgnoreCase))
                {
                    antigua.Identificador = foto.Identificador;
                    antigua.Latitud = foto.Latitud;
                    antigua.Longitud = foto.Longitud;

                    if (foto.Fecha.HasValue)
                        antigua.Fecha = foto.Fecha.Value;

                    adoptadas.Add(antigua);
                    porNombre.Remove(foto.Nombre);
                    continue;
                }

                nuevas.Add(new GeoFoto
                {
                    Identificador = foto.Identificador,
                    NombreFoto = foto.Nombre,
                    Latitud = foto.Latitud,
                    Longitud = foto.Longitud,
                    Altura = 0,
                    Fecha = foto.Fecha ?? DateTime.Now
                });
            }

            await _repositorio.AddRangeAsync(nuevas);
            await _repositorio.UpdateRangeAsync(adoptadas);
            await CargarAsync();

            var añadidas = nuevas.Count + adoptadas.Count;

            Estado = añadidas > 0
                ? $"Se añadieron {añadidas} foto(s) de {resultado.Revisadas} revisada(s)."
                : $"No hay fotos nuevas con GPS ({resultado.Revisadas} revisada(s)).";
        }
        catch (OperationCanceledException)
        {
            Estado = "Búsqueda cancelada.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private Task VerMapaAsync() => Shell.Current.GoToAsync("mapa");

    [RelayCommand]
    private Task AbrirFotoAsync(FotoItemViewModel? item)
        => item is null
            ? Task.CompletedTask
            : Shell.Current.GoToAsync($"foto?id={item.Foto.Id}");
}
