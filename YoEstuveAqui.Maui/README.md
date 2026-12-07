# Yo Estuve Aquí — versión .NET MAUI

Reescritura moderna de la app original para Windows Phone 7. Misma idea
(ver sobre un mapa las fotos que llevan coordenadas GPS en sus metadatos),
pero sobre **.NET 11 + MAUI** para Android, iOS, Mac Catalyst y Windows.

## Estructura

```
YoEstuveAqui.Maui/
├─ Models/
│  └─ GeoFoto.cs                  Modelo persistido (sustituye al de LINQ to SQL)
├─ Data/
│  ├─ PhotoDbContext.cs           DbContext de EF Core + SQLite
│  ├─ IPhotoRepository.cs
│  └─ PhotoRepository.cs          EnsureCreated + operaciones CRUD
├─ Services/
│  ├─ IExifService.cs
│  ├─ ExifService.cs              MetadataExtractor (sustituye a ExifLib)
│  ├─ IPhotoLibraryService.cs
│  └─ PhotoLibraryService.cs      FilePicker + caché en memoria
├─ ViewModels/
│  ├─ MainViewModel.cs            Lista, búsqueda de fotos, navegación
│  ├─ FotoItemViewModel.cs
│  ├─ MapViewModel.cs
│  └─ FotoViewModel.cs
├─ Views/
│  ├─ MainPage.xaml(.cs)          Rejilla de fotos (CollectionView)
│  ├─ MapPage.xaml(.cs)           WebView + MapLibre/OpenFreeMap
│  └─ FotoPage.xaml(.cs)          Detalle de la foto
├─ Resources/Raw/mapa.html        Mapa MapLibre + OpenFreeMap (sin claves)
├─ AppShell.xaml(.cs)             Navegación Shell + rutas con DI
├─ DiRouteFactory.cs              Resuelve páginas desde el contenedor
└─ MauiProgram.cs                 Registro de servicios y ViewModels
```

## Requisitos

- .NET 11 SDK
- Workloads MAUI: `dotnet workload install maui`
- Visual Studio 2022/2026 con la carga de trabajo **.NET Multi-platform App UI**
  (o VS Code + extensión .NET MAUI)

## Compilar y ejecutar

```powershell
# Windows
dotnet build YoEstuveAqui.Maui -f net11.0-windows10.0.19041.0
dotnet run   --project YoEstuveAqui.Maui -f net11.0-windows10.0.19041.0

# Android (emulador o dispositivo)
dotnet build YoEstuveAqui.Maui -f net11.0-android
dotnet run   --project YoEstuveAqui.Maui -f net11.0-android

# iOS / Mac Catalyst (requiere Mac)
dotnet build YoEstuveAqui.Maui -f net11.0-ios
```

## Qué está implementado

- Modelo de datos y persistencia en SQLite con EF Core (`geofotos.db3` en
  `FileSystem.AppDataDirectory`).
- Lectura de latitud/longitud/fecha desde EXIF con MetadataExtractor.
- Selección de fotos con `FilePicker` (funciona en las cuatro plataformas sin
  permisos adicionales).
- Rejilla de fotos con miniaturas y coordenadas.
- Mapa MapLibre GL + teselas vectoriales de OpenFreeMap (sin clave) con una
  chincheta por foto; al pulsar una chincheta se abre la foto.
- Navegación con Shell e inyección de dependencias por constructor.
- MVVM con CommunityToolkit.Mvvm (propiedades parciales, `[RelayCommand]`).

## Qué falta / siguientes pasos

1. **Rastreo automático de la galería.** `FilePicker` obliga al usuario a
   elegir fotos. Para reproducir el comportamiento original hay que crear una
   implementación de `IPhotoLibraryService` por plataforma:
   - Android: `MediaStore.Images.Media` (`READ_MEDIA_IMAGES` en Android 13+).
   - iOS/Mac Catalyst: `Photos.PHPhotoLibrary` / `PHAsset`
     (añadir `NSPhotoLibraryUsageDescription` en `Info.plist`).
   - Windows: `KnownFolders.PicturesLibrary`.
2. **Miniaturas entre arranques.** Ahora se cachean en memoria al seleccionar.
   Con el acceso por plataforma se pueden resolver por nombre desde la galería.
3. **Nombre del lugar (`NToponimo`).** El campo ya existe; se puede rellenar con
   un geocoder (Nominatim, Azure Maps, Google) al añadir la foto.
4. **Pantalla «Más apps».** La original usaba Coding4Fun y enlazaba a la tienda
   de WP7 (desaparecida). Se ha omitido; si quieres, se sustituye por un enlace
   a tu web o a la ficha de la app.
5. **Claves de mapas.** La solución actual (MapLibre + OpenFreeMap) no necesita
   clave ni registro, y vale también para uso comercial. Si en el futuro quieres
   más estilos, OpenFreeMap publica `liberty`, `bright`, `positron`, `dark` y
   `fiord` en `https://tiles.openfreemap.org/styles/<estilo>`.
   Alternativas con clave: MapTiler, Stadia, Thunderforest o Azure Maps. Con
   `Microsoft.Maui.Controls.Maps` harían falta clave de Google Maps (Android) y
   de Azure Maps (Windows).

## Equivalencias con el proyecto WP7

| WP7 / Silverlight | Esta versión |
|---|---|
| `PhoneApplicationPage` + `NavigationService` | `ContentPage` + Shell |
| `ApplicationBar` | `ToolbarItem` |
| `SystemTray.ProgressIndicator` | `ActivityIndicator` |
| `BackgroundWorker` + `Dispatcher` | `async/await` |
| `MessageBox.Show` | `DisplayAlertAsync` |
| `MediaLibrary` / XNA | `FilePicker` (+ plataforma, pendiente) |
| `ExifLib` | MetadataExtractor |
| LINQ to SQL (`isostore:/db.sdf`) | EF Core + SQLite |
| `BitmapImage.SetSource` | `ImageSource.FromStream` |
| `Coding4Fun.AppsListControl` | `CollectionView` (pantalla omitida) |
| `DeviceExtendedProperties` (memoria) | Eliminado |

## Notas

- La base de datos `.sdf` de WP7 **no** se puede abrir desde SQLite; al ser el
  escaneo idempotente (se comprueba `NombreFoto`), basta con volver a buscar las
  fotos.
- La clave de Bing Maps que estaba en `VistaMapa.xaml` del proyecto original
  quedó expuesta: **revócala** en el portal correspondiente.
