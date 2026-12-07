using YoEstuveAqui.Maui.ViewModels;

namespace YoEstuveAqui.Maui.Views;

[QueryProperty(nameof(Nombre), "nombre")]
public partial class FotoPage : ContentPage
{
    private readonly FotoViewModel _viewModel;

    public FotoPage(FotoViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    public string Nombre
    {
        set => _viewModel.Nombre = value;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.CargarAsync();
    }
}
