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
│  ├─ IPhotoLibraryService.cs     Contrato de acceso a la galería
│  └─ PhotoLibraryService.Apple.cs  Implementación iOS/Mac Catalyst (Photos)
├─ Platforms/
│  ├─ Android/PhotoLibraryService.cs   MediaStore (galería)
│  └─ Windows/PhotoLibraryService.cs   Carpeta Imágenes + EXIF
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
- Lectura de latitud/longitud/fecha desde EXIF con MetadataExtractor (Windows)
  o desde las API de la galería (Android, iOS).
- **Escaneo automático de la galería** por plataforma, sin selector de archivos:
  - **Android:** `MediaStore.Images.Media`, con respaldo al EXIF del archivo
    cuando las columnas de coordenadas vienen vacías (Android 10+).
  - **iOS/Mac Catalyst:** framework `Photos` (`PHAsset`), incluido el acceso
    limitado de iOS 14+.
  - **Windows:** carpeta Imágenes del usuario (y la de OneDrive si existe),
    leyendo el EXIF de cada archivo.
- Rejilla de fotos con miniaturas (generadas a 320 px, con la orientación EXIF
  corregida en Android) y coordenadas.
- Mapa MapLibre GL + teselas vectoriales de OpenFreeMap (sin clave) con una
  chincheta por foto; al pulsar una chincheta se abre la foto.
- Navegación con Shell e inyección de dependencias por constructor.
- MVVM con CommunityToolkit.Mvvm (propiedades parciales, `[RelayCommand]`).

## Permisos

| Plataforma | Permiso | Dónde se declara |
|---|---|---|
| Android 13+ | `READ_MEDIA_IMAGES` | `Platforms/Android/AndroidManifest.xml` |
| Android ≤ 12 | `READ_EXTERNAL_STORAGE` | `Platforms/Android/AndroidManifest.xml` |
| iOS | `NSPhotoLibraryUsageDescription` | `Platforms/iOS/Info.plist` |
| Mac Catalyst | `NSPhotoLibraryUsageDescription` + `com.apple.security.personal-information.photos-library` | `Info.plist` + `Entitlements.plist` |
| Windows | Ninguno | — |

El permiso se pide la primera vez que se pulsa «Buscar fotos»; si se deniega,
la app lo indica y no escanea.

## Qué falta / siguientes pasos

1. **Nombre del lugar (`NToponimo`).** El campo ya existe; se puede rellenar con
   un geocoder (Nominatim, Azure Maps, Google) al añadir la foto.
2. **Pantalla «Más apps».** La original usaba Coding4Fun y enlazaba a la tienda
   de WP7 (desaparecida). Se ha omitido; si quieres, se sustituye por un enlace
   a tu web o a la ficha de la app.
3. **Claves de mapas.** La solución actual (MapLibre + OpenFreeMap) no necesita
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
| `MediaLibrary` / XNA | `MediaStore` (Android), `Photos` (Apple), carpeta Imágenes (Windows) |
| `ExifLib` | MetadataExtractor |
| LINQ to SQL (`isostore:/db.sdf`) | EF Core + SQLite |
| `BitmapImage.SetSource` | `ImageSource.FromStream` |
| `Coding4Fun.AppsListControl` | `CollectionView` (pantalla omitida) |
| `DeviceExtendedProperties` (memoria) | Eliminado |

## Notas

- La base de datos `.sdf` de WP7 **no** se puede abrir desde SQLite; al ser el
  escaneo idempotente (se comprueba el identificador de cada foto), basta con
  volver a buscar las fotos.
- Las fotos guardadas con la primera versión (solo nombre, sin identificador) se
  migran automáticamente: el escaneo les asigna su ruta real en lugar de crear
  un duplicado.
- La clave de Bing Maps que estaba en `VistaMapa.xaml` del proyecto original
  quedó expuesta: **revócala** en el portal correspondiente.
