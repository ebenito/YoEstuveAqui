using System.Collections.Concurrent;
using Microsoft.Maui.Storage;

namespace YoEstuveAqui.Maui.Services;

public sealed class PhotoLibraryService : IPhotoLibraryService
{
    private readonly ConcurrentDictionary<string, byte[]> _cache =
        new(StringComparer.OrdinalIgnoreCase);

    public async Task<IReadOnlyList<string>> PickPhotosAsync(CancellationToken ct = default)
    {
        var files = await FilePicker.Default.PickMultipleAsync(new PickOptions
        {
            PickerTitle = "Selecciona fotos con información GPS",
            FileTypes = FilePickerFileType.Images
        });

        if (files is null)
            return Array.Empty<string>();

        var nombres = new List<string>();

        foreach (var file in files)
        {
            ct.ThrowIfCancellationRequested();

            var nombre = file.FileName ?? Path.GetFileName(file.FullPath);
            if (string.IsNullOrWhiteSpace(nombre))
                continue;

            using var origen = await file.OpenReadAsync();
            using var buffer = new MemoryStream();
            await origen.CopyToAsync(buffer, ct);

            _cache[nombre] = buffer.ToArray();
            nombres.Add(nombre);
        }

        return nombres;
    }

    public Task<byte[]?> GetBytesAsync(string nombreFoto, CancellationToken ct = default)
        => Task.FromResult(_cache.TryGetValue(nombreFoto, out var bytes) ? bytes : null);
}
