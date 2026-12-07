using System.Text.Json;
using Microsoft.Maui.Storage;
using YoEstuveAqui.Maui.ViewModels;

namespace YoEstuveAqui.Maui.Views;

public partial class MapPage : ContentPage
{
    private const string EsquemaFoto = "yestuveaqui://foto";

    private readonly MapViewModel _viewModel;
    private bool _htmlCargado;

    public MapPage(MapViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.CargarAsync();

        if (!_htmlCargado)
        {
            var html = await LeerRecursoAsync("mapa.html");
            MapaWeb.Source = new HtmlWebViewSource { Html = html };
            _htmlCargado = true;
        }
        else
        {
            await EnviarPinesAsync();
        }
    }

    private static async Task<string> LeerRecursoAsync(string nombre)
    {
        using var stream = await FileSystem.OpenAppPackageFileAsync(nombre);
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync();
    }

    private async void OnMapaNavigated(object? sender, WebNavigatedEventArgs e)
        => await EnviarPinesAsync();

    private async Task EnviarPinesAsync()
    {
        var json = JsonSerializer.Serialize(
            _viewModel.Pines,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        await MapaWeb.EvaluateJavaScriptAsync($"window.yoEstuveAqui?.mostrarPines({json});");
    }

    private async void OnMapaNavigating(object? sender, WebNavigatingEventArgs e)
    {
        if (!e.Url.StartsWith(EsquemaFoto, StringComparison.OrdinalIgnoreCase))
            return;

        // La web del mapa pide abrir una foto: cancelamos la navegación y
        // navegamos con Shell a la página de detalle.
        e.Cancel = true;

        var indice = e.Url.IndexOf('?');
        var nombre = indice >= 0 ? e.Url[(indice + 1)..] : string.Empty;
        nombre = nombre.Replace("nombre=", string.Empty, StringComparison.OrdinalIgnoreCase);
        nombre = Uri.UnescapeDataString(nombre);

        if (string.IsNullOrWhiteSpace(nombre))
            return;

        await Shell.Current.GoToAsync($"foto?nombre={Uri.EscapeDataString(nombre)}");
    }
}
