using CommunityToolkit.Mvvm.ComponentModel;
using YoEstuveAqui.Maui.Data;
using YoEstuveAqui.Maui.Services;

namespace YoEstuveAqui.Maui.ViewModels;

public partial class FotoViewModel : ObservableObject
{
    private readonly IPhotoRepository _repositorio;
    private readonly IPhotoLibraryService _galeria;

    public FotoViewModel(IPhotoRepository repositorio, IPhotoLibraryService galeria)
    {
        _repositorio = repositorio;
        _galeria = galeria;
        Nombre = string.Empty;
    }

    [ObservableProperty]
    public partial int FotoId { get; set; }

    [ObservableProperty]
    public partial string Nombre { get; set; }

    [ObservableProperty]
    public partial ImageSource? Imagen { get; set; }

    [ObservableProperty]
    public partial string? Detalle { get; set; }

    public async Task CargarAsync()
    {
        var foto = await _repositorio.GetByIdAsync(FotoId);

        if (foto is null)
        {
            Detalle = "No se encontró la foto.";
            return;
        }

        Nombre = foto.NombreFoto;
        Detalle = $"{foto.Latitud:F5}, {foto.Longitud:F5} · {foto.Fecha:d}";

        var identificador = foto.Identificador ?? foto.NombreFoto;
        var bytes = await _galeria.GetBytesAsync(identificador);

        if (bytes is not null)
            Imagen = ImageSource.FromStream(() => new MemoryStream(bytes));
    }
}
