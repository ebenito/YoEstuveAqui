using YoEstuveAqui.Maui.ViewModels;

namespace YoEstuveAqui.Maui.Views;

public partial class MainPage : ContentPage
{
    private readonly MainViewModel _viewModel;

    public MainPage(MainViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.CargarAsync();
    }

    private async void OnSeleccionCambiada(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not FotoItemViewModel item)
            return;

        // Limpiamos la selección para poder volver a pulsar la misma foto.
        if (sender is CollectionView lista)
            lista.SelectedItem = null;

        await _viewModel.AbrirFotoCommand.ExecuteAsync(item);
    }
}
