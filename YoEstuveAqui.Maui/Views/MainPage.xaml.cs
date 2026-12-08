using YoEstuveAqui.Maui.ViewModels;

namespace YoEstuveAqui.Maui.Views;

public partial class MainPage : ContentPage
{
    private const double LadoMinimo = 64;

    /// <summary>Margen total entre dos fotos (3 a cada lado).</summary>
    private const double Separacion = 6;

    /// <summary>Espacio reservado para la barra de desplazamiento vertical.</summary>
    private const double ReservaScroll = 12;

    private readonly MainViewModel _viewModel;

    public MainPage(MainViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;

        ScrollFotos.SizeChanged += (_, _) => AjustarRejilla();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        AjustarRejilla();
        await _viewModel.CargarAsync();
    }

    /// <summary>
    /// Calcula el lado cuadrado de cada miniatura según el ancho disponible.
    /// El <see cref="FlexLayout"/> reparte las fotos en filas de 3 (móvil) o 4
    /// (tablet y escritorio) usando ese ancho.
    /// </summary>
    private void AjustarRejilla()
    {
        var ancho = ScrollFotos.Width;
        if (ancho <= 0)
            return;

        var columnas = DeviceInfo.Idiom == DeviceIdiom.Phone || ancho < 900 ? 3 : 4;
        var util = Math.Max(ancho - ReservaScroll, 0);
        var lado = (util - Separacion * columnas) / columnas;

        _viewModel.LadoMiniatura = Math.Max(lado, LadoMinimo);
    }

    private async void OnFotoTapped(object? sender, TappedEventArgs e)
    {
        if (sender is BindableObject { BindingContext: FotoItemViewModel item })
            await _viewModel.AbrirFotoCommand.ExecuteAsync(item);
    }
}
