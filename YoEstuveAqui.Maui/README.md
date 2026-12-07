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

## Publicar en la Microsoft Store

La Store solo acepta paquetes **MSIX** (`.msixupload`). El proyecto ya está
preparado: en `Debug` se ejecuta sin empaquetar (para `dotnet run`), y en
`Release` se empaqueta. Para generar el paquete de tienda:

1. **Reserva el nombre de la app** en [Partner Center](https://partner.microsoft.com/dashboard)
   (Aplicaciones y juegos → Nuevo producto → Reservar nombre).
2. En **Producto → Identidad del producto** copia dos valores:
   - **Package identity name** (por ejemplo `12345EstebanBenito.YoEstuveAqui`).
   - **Publisher** (con formato `CN=...`).
3. Rellena la identidad en `Platforms/Windows/Package.appxmanifest`:

   ```xml
   <Identity Name="12345EstebanBenito.YoEstuveAqui"
             Publisher="CN=12345678-1234-1234-1234-123456789012"
             Version="0.0.0.0" />
   ```

   Ajusta también `PublisherDisplayName` al nombre de editor de tu cuenta.
   En Visual Studio, **Asociar aplicación a la Store** hace este paso solo
   (crea `Package.StoreAssociation.xml`).

4. Genera el paquete. Con la CLI:

   ```powershell
   dotnet publish YoEstuveAqui.Maui `
     -f net11.0-windows10.0.19041.0 `
     -c Release `
     -p:StorePackage=true
   ```

   O desde Visual Studio, con el perfil **MSIX-win-x64** (configuración
   Release): **Publicar → Publicar** o **Crear paquetes de aplicación**.

   El resultado queda en
   `YoEstuveAqui.Maui/AppPackages/YoEstuveAqui.Maui_<versión>_x64.msixupload`.

5. Súbelo en Partner Center en **Paquetes → Cargar paquete**.

Notas:

- El paquete se genera **sin firmar**: la Store lo firma al publicarlo. No hace
  falta certificado ni `PackageCertificateKeyFile`.
- Si la identidad sigue siendo la de ejemplo, el comando se detiene con un
  error explicando qué falta, en vez de dejar que Partner Center lo rechace.
- La versión del paquete es la de `<Identity Version>` del manifiesto. Si se
  deja en `0.0.0.0`, el build la calcula con `ApplicationDisplayVersion` +
  `ApplicationVersion` (`2.0` + `1` → `2.0.0.1`). Cada envío debe tener una
  versión mayor.
- El paquete es **x64**. Para publicar también en ARM64, genera otro paquete con
  `-p:RuntimeIdentifier=win-arm64` y súbelo en el mismo envío.
- En Visual Studio, la configuración debe ser **Release** (en Debug la app se
  ejecuta sin empaquetar y el asistente no aparece; si aun así no sale, recarga
  el proyecto).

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

## Privacidad

La app no recopila datos en servidores: las fotos, sus coordenadas y el índice
local se quedan en el dispositivo. La única conexión a Internet descarga la
librería del mapa (unpkg) y las teselas (OpenFreeMap).

El texto publicado está en [`../docs/privacidad.html`](../docs/privacidad.html).
Para la ficha de la Store se activa GitHub Pages con la carpeta `/docs` y se usa
`https://ebenito.github.io/YoEstuveAqui/privacidad.html` como **Privacy policy
URL**. Los detalles están en el [README raíz](../README.md#privacidad).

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
