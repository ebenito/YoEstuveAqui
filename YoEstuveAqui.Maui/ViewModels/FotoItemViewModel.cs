using CommunityToolkit.Mvvm.ComponentModel;
using YoEstuveAqui.Maui.Models;

namespace YoEstuveAqui.Maui.ViewModels;

/// <summary>Elemento de la rejilla de fotos (equivalente al item del ListBox original).</summary>
public partial class FotoItemViewModel : ObservableObject
{
    public FotoItemViewModel(GeoFoto foto) => Foto = foto;

    public GeoFoto Foto { get; }

    public string NombreFoto => Foto.NombreFoto;

    public string Coordenadas => $"{Foto.Latitud:F5}, {Foto.Longitud:F5}";

    public string FechaTexto => Foto.Fecha.ToString("d");

    [ObservableProperty]
    public partial ImageSource? Miniatura { get; set; }
}
