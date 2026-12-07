using YoEstuveAqui.Maui.ViewModels;

namespace YoEstuveAqui.Maui.Views;

[QueryProperty(nameof(FotoId), "id")]
public partial class FotoPage : ContentPage
{
    private readonly FotoViewModel _viewModel;

    public FotoPage(FotoViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    /// <summary>Identificador de la foto en la base de datos (parámetro de ruta).</summary>
    public string FotoId
    {
        set => _viewModel.FotoId = int.TryParse(value, out var id) ? id : 0;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.CargarAsync();
    }
}
