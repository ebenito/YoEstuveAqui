using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YoEstuveAqui.Maui.Data;
using YoEstuveAqui.Maui.Models;
using YoEstuveAqui.Maui.Services;

namespace YoEstuveAqui.Maui.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IPhotoRepository _repositorio;
    private readonly IExifService _exif;
    private readonly IPhotoLibraryService _galeria;

    public MainViewModel(
        IPhotoRepository repositorio,
        IExifService exif,
        IPhotoLibraryService galeria)
    {
        _repositorio = repositorio;
        _exif = exif;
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

                var bytes = await _galeria.GetBytesAsync(foto.NombreFoto);
                if (bytes is not null)
                    item.Miniatura = ImageSource.FromStream(() => new MemoryStream(bytes));

                Fotos.Add(item);
            }

            Estado = Fotos.Count == 0
                ? "Aún no ha buscado fotos con geolocalización. Use el botón «Buscar fotos»."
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
            "Seleccione las fotos de las que quiera extraer la ubicación GPS. " +
            "Este proceso puede tardar un poco.",
            "Continuar",
            "Cancelar");

        if (!continuar)
            return;

        IsBusy = true;
        try
        {
            var nombres = await _galeria.PickPhotosAsync();

            if (nombres.Count == 0)
            {
                Estado = "No se seleccionó ninguna foto.";
                return;
            }

            var nuevos = 0;

            foreach (var nombre in nombres)
            {
                if (await _repositorio.ExistsByNameAsync(nombre))
                    continue;

                var bytes = await _galeria.GetBytesAsync(nombre);
                if (bytes is null)
                    continue;

                using var stream = new MemoryStream(bytes);
                var ubicacion = await _exif.ReadLocationAsync(stream);

                if (ubicacion is null)
                    continue;

                await _repositorio.AddAsync(new GeoFoto
                {
                    NombreFoto = nombre,
                    Latitud = ubicacion.Latitud,
                    Longitud = ubicacion.Longitud,
                    Altura = 0,
                    Fecha = ubicacion.Fecha ?? DateTime.Now
                });

                nuevos++;
            }

            await CargarAsync();

            Estado = nuevos > 0
                ? $"Se añadieron {nuevos} foto(s) con ubicación."
                : "No se encontraron fotos nuevas con información GPS.";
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
            : Shell.Current.GoToAsync($"foto?nombre={Uri.EscapeDataString(item.NombreFoto)}");
}
