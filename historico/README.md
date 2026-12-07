# Archivo histórico: Yo Estuve Aquí para Windows Phone

Este directorio conserva, como **documento histórico**, el proyecto original de
la app para Windows Phone, del que nace la versión .NET MAUI de este repositorio.

## Contenido

| Archivo | Qué es |
|---|---|
| `YoEstuveAqui_WindowsPhone.zip` | Código fuente completo del proyecto original (2013), tal cual se conservó. |

Dentro del zip:

- `YoEstuveAqui/YoEstuveAqui/` — proyecto **Windows Phone 7** (Silverlight),
  con `YoEstuveAqui.csproj` y la solución `YoEstuveAqui_2012.sln`.
- `YoEstuveAqui/YEA_WP8/` — variante para **Windows Phone 8**.
- `YoEstuveAqui/YoEstuveAqui/ExifLib/` — lector EXIF propio incluido en el proyecto.
- `YoEstuveAqui/YoEstuveAqui/Imagenes/` — recursos gráficos y fotos de ejemplo.

## Cómo consultarlo

No hace falta SDK ni Visual Studio para leerlo: descomprime el zip y abre los
archivos `.xaml` / `.cs` con cualquier editor.

Para compilarlo haría falta Visual Studio 2012 (o 2010) con el SDK de Windows
Phone 7.1/8.0 y un sistema Windows compatible; hoy es un entorno prácticamente
imposible de reproducir. Por eso se guarda como referencia, no como proyecto
activo.

## Por qué está aquí

Sirve para comparar la implementación original con la migración:

| Concepto | WP7 (2013) | .NET MAUI (actual) |
|---|---|---|
| Páginas | `PhoneApplicationPage` | `ContentPage` + Shell |
| Datos | LINQ to SQL (`FotosDataContext`) | EF Core + SQLite |
| EXIF | `ExifLib` (propia) | MetadataExtractor |
| Mapa | `Microsoft.Phone.Controls.Maps` (Bing) | MapLibre GL + OpenFreeMap |
| MVVM | code-behind + `INotifyPropertyChanged` | CommunityToolkit.Mvvm |

## Aviso sobre credenciales

`YoEstuveAqui/YoEstuveAqui/VistaMapa.xaml` contiene una **clave de Bing Maps de
2013** escrita en el XAML. Se conserva porque forma parte del documento
histórico, pero:

- esa clave está **caducada** y el control de mapas de Bing para Windows Phone
  ya no existe;
- **no debe reutilizarse** en ningún proyecto actual;
- si la cuenta de Azure/Bing Maps de la que salió sigue activa, conviene
  revocarla en el portal.

La versión .NET MAUI no usa ninguna clave: el mapa se dibuja con MapLibre GL y
teselas de OpenFreeMap.
