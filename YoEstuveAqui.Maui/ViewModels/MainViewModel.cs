using System.Collections.ObjectModel;
using CommunityToolkit.Maui.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YoEstuveAqui.Maui.Data;
using YoEstuveAqui.Maui.Models;
using YoEstuveAqui.Maui.Services;

namespace YoEstuveAqui.Maui.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IPhotoRepository _repositorio;
    private readonly IPhotoLibraryService _galeria;
    private readonly IFolderPicker _selectorCarpeta;

    public MainViewModel(
        IPhotoRepository repositorio,
        IPhotoLibraryService galeria,
        IFolderPicker selectorCarpeta)
    {
        _repositorio = repositorio;
        _galeria = galeria;
        _selectorCarpeta = selectorCarpeta;
    }

    public ObservableCollection<FotoItemViewModel> Fotos { get; } = new();

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial string? Estado { get; set; }

    /// <summary>
    /// Lado de las miniaturas en la rejilla. La página lo actualiza al cambiar
    /// el tamaño de la ventana; se propaga a las fotos ya cargadas.
    /// </summary>
    [ObservableProperty]
    public partial double LadoMiniatura { get; set; } = 108;

    partial void OnLadoMiniaturaChanged(double value)
    {
        foreach (var foto in Fotos)
            foto.Lado = value;
    }

    /// <summary>Indica si no hay ninguna foto, para mostrar el aviso de la galería.</summary>
    [ObservableProperty]
    public partial bool SinFotos { get; set; }

    [RelayCommand]
    public async Task CargarAsync()
    {
        IsBusy = true;
        try
        {
            var fotos = await _repositorio.GetAllAsync();

            Fotos.Clear();
            SinFotos = false;

            foreach (var foto in fotos)
            {
                var item = new FotoItemViewModel(foto) { Lado = LadoMiniatura };

                // Se añade antes de cargar la miniatura para que reciba los
                // ajustes de tamaño que llegan mientras se carga.
                Fotos.Add(item);

                if (!string.IsNullOrEmpty(foto.Identificador))
                {
                    // Se pide algo más de resolución que el tamaño en pantalla
                    // para que no se vea borrosa en pantallas de alta densidad.
                    var ladoServicio = (int)Math.Clamp(LadoMiniatura, 320, 640);
                    var miniatura = await _galeria.GetThumbnailAsync(foto.Identificador, ladoServicio);
                    if (miniatura is not null)
                        item.Miniatura = ImageSource.FromStream(() => new MemoryStream(miniatura));
                }
            }

            SinFotos = Fotos.Count == 0;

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
            var añadidas = await AgregarResultadoAsync(resultado);

            Estado = añadidas > 0
                ? $"Se añadieron {añadidas} foto(s) de {resultado.Revisadas} revisada(s)."
                : $"No hay fotos nuevas con GPS ({resultado.Revisadas} revisada(s)).";
        }
        catch (OperationCanceledException)
        {
            Estado = "Búsqueda cancelada.";
        }
        catch (Exception ex)
        {
            Estado = $"No se pudo revisar la galería: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Añade a la base de datos las fotos encontradas, sin duplicar las que ya
    /// existen. Devuelve cuántas se añadieron o adoptaron.
    /// </summary>
    private async Task<int> AgregarResultadoAsync(ResultadoEscaneo resultado)
    {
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

        return nuevas.Count + adoptadas.Count;
    }

    [RelayCommand]
    private async Task ElegirCarpetaAsync()
    {
        FolderPickerResult seleccion;
        try
        {
            seleccion = await _selectorCarpeta.PickAsync();
        }
        catch (Exception ex)
        {
            Estado = $"No se pudo abrir el selector de carpetas: {ex.Message}";
            return;
        }

        if (!seleccion.IsSuccessful || seleccion.Folder is null)
        {
            if (seleccion.Exception is not OperationCanceledException)
                Estado = $"No se pudo elegir la carpeta: {seleccion.Exception?.Message}";
            return;
        }

        var carpeta = seleccion.Folder;
        var continuar = await Shell.Current.DisplayAlertAsync(
            "Elegir carpeta",
            $"Se revisarán las fotos de «{carpeta.Name}» y se añadirán las que tengan " +
            "coordenadas GPS.",
            "Continuar",
            "Cancelar");

        if (!continuar)
            return;

        IsBusy = true;
        try
        {
            if (!await _galeria.RequestFolderAccessAsync())
            {
                Estado = "No hay permiso para leer imágenes. Actívelo en los ajustes del sistema.";
                return;
            }

            Estado = $"Revisando «{carpeta.Name}»…";

            var progreso = new Progress<int>(revisadas =>
                Estado = $"Revisando «{carpeta.Name}»… {revisadas} foto(s).");

            var resultado = await _galeria.ScanFolderAsync(carpeta.Path, progreso);
            var añadidas = await AgregarResultadoAsync(resultado);

            Estado = añadidas > 0
                ? $"Se añadieron {añadidas} foto(s) de {resultado.Revisadas} revisada(s) en «{carpeta.Name}»."
                : $"No hay fotos nuevas con GPS en «{carpeta.Name}» ({resultado.Revisadas} revisada(s)).";
        }
        catch (OperationCanceledException)
        {
            Estado = "Búsqueda cancelada.";
        }
        catch (Exception ex)
        {
            Estado = $"No se pudo revisar la carpeta: {ex.Message}";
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
