# Yo Estuve Aquí — .NET MAUI

Reescritura moderna de la app original para **Windows Phone 7**. Muestra sobre
un mapa las fotos que llevan coordenadas GPS en sus metadatos EXIF.

- **Proyecto:** [`YoEstuveAqui.Maui/`](YoEstuveAqui.Maui/)
- **Solución:** [`YoEstuveAqui.Maui.slnx`](YoEstuveAqui.Maui.slnx)
- **Documentación detallada:** [`YoEstuveAqui.Maui/README.md`](YoEstuveAqui.Maui/README.md)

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

## Estructura

- `Models/` — `GeoFoto` (modelo persistido).
- `Data/` — EF Core + SQLite (`PhotoDbContext`, `PhotoRepository`).
- `Services/` — EXIF con MetadataExtractor y acceso a la galería.
- `ViewModels/` — MVVM con CommunityToolkit.Mvvm.
- `Views/` — rejilla de fotos, mapa Leaflet/CARTO y detalle.
- `Platforms/` — código específico de Android, iOS, Mac Catalyst y Windows.

## Notas

- La versión original de Windows Phone no forma parte de este repositorio.
- Las teselas del mapa son de CARTO (uso no comercial). Para uso comercial,
  cambia a un proveedor con plan o a OpenFreeMap + MapLibre.
