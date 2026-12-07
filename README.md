# Yo Estuve Aquí — .NET MAUI

Reescritura moderna de la app original para **Windows Phone 7**. Muestra sobre
un mapa las fotos que llevan coordenadas GPS en sus metadatos EXIF.

- **Proyecto:** [`YoEstuveAqui.Maui/`](YoEstuveAqui.Maui/)
- **Solución:** [`YoEstuveAqui.Maui.slnx`](YoEstuveAqui.Maui.slnx)
- **Documentación detallada:** [`YoEstuveAqui.Maui/README.md`](YoEstuveAqui.Maui/README.md)
- **Proyecto original (archivo histórico):** [`historico/`](historico/)

## Plataformas

Android, iOS, Mac Catalyst y Windows (WinUI 3) sobre .NET 11.

## Compilar y ejecutar

```powershell
# Windows
dotnet build YoEstuveAqui.Maui -f net11.0-windows10.0.19041.0
dotnet run   --project YoEstuveAqui.Maui -f net11.0-windows10.0.19041.0

# Android
dotnet build YoEstuveAqui.Maui -f net11.0-android
```

## Publicar en la Microsoft Store

```powershell
dotnet publish YoEstuveAqui.Maui -f net11.0-windows10.0.19041.0 -c Release -p:StorePackage=true
```

Genera el `.msixupload` de la tienda en `YoEstuveAqui.Maui/AppPackages/`. Antes
hay que poner en `Platforms/Windows/Package.appxmanifest` la identidad que
asigna Partner Center; los pasos están en la
[documentación detallada](YoEstuveAqui.Maui/README.md#publicar-en-la-microsoft-store).

## Privacidad

La política de privacidad está en [`docs/privacidad.html`](docs/privacidad.html).
La app no recopila datos: las fotos y sus coordenadas se quedan en el
dispositivo y la única conexión a Internet es la descarga del mapa.

Para publicarla con GitHub Pages: **Settings → Pages → Source: Deploy from a
branch → `main` / `/docs`**. La URL queda como
`https://ebenito.github.io/YoEstuveAqui/privacidad.html` y es la que se pega en
Partner Center, en **Propiedades → Dirección URL de la directiva de privacidad**.

## Estructura

- `Models/` — `GeoFoto` (modelo persistido).
- `Data/` — EF Core + SQLite (`PhotoDbContext`, `PhotoRepository`).
- `Services/` — EXIF con MetadataExtractor y acceso a la galería.
- `ViewModels/` — MVVM con CommunityToolkit.Mvvm.
- `Views/` — rejilla de fotos, mapa MapLibre/OpenFreeMap y detalle.
- `Platforms/` — código específico de Android, iOS, Mac Catalyst y Windows.
- `historico/` — código fuente original de Windows Phone (2013), como documento
  histórico. No se compila.

## Notas

- El proyecto original de Windows Phone se conserva sin descomprimir en
  [`historico/`](historico/), como referencia histórica.
- El mapa usa MapLibre GL con teselas vectoriales de OpenFreeMap: gratuito, sin
  clave ni registro, también para uso comercial.
