using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using YoEstuveAqui.Maui.Data;

namespace YoEstuveAqui.Maui.ViewModels;

/// <summary>Chincheta del mapa. Se serializa a JSON para MapLibre.</summary>
public sealed record MapPin(int Id, string Nombre, double Latitud, double Longitud);

public partial class MapViewModel : ObservableObject
{
    private readonly IPhotoRepository _repositorio;

    public MapViewModel(IPhotoRepository repositorio) => _repositorio = repositorio;

    public ObservableCollection<MapPin> Pines { get; } = new();

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    public async Task CargarAsync()
    {
        IsBusy = true;
        try
        {
            var fotos = await _repositorio.GetAllAsync();

            Pines.Clear();
            foreach (var foto in fotos)
                Pines.Add(new MapPin(foto.Id, foto.NombreFoto, foto.Latitud, foto.Longitud));
        }
        finally
        {
            IsBusy = false;
        }
    }
}
