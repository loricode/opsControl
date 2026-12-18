using OpsControl.Application.Importing;

namespace OpsControl.Infrastructure.Importing;

/// <summary>Una carpeta del servidor. El archivo vive aquí solo mientras espera su turno: al procesarse se borra.</summary>
internal sealed class LocalFileStore : IFileStore
{
    private readonly string _root;

    public LocalFileStore(string root)
    {
        _root = root;
        Directory.CreateDirectory(_root);
    }

    public async Task SaveAsync(string name, Stream content, CancellationToken cancellationToken)
    {
        await using var file = File.Create(PathOf(name));
        await content.CopyToAsync(file, cancellationToken);
    }

    public Stream OpenRead(string name) => File.OpenRead(PathOf(name));

    public void Delete(string name) => File.Delete(PathOf(name));

    // El nombre lo pone el sistema (id del lote), pero nunca está de más: nada de "..\..\" fuera de la carpeta
    private string PathOf(string name) =>
        Path.GetFileName(name) == name ? Path.Combine(_root, name) : throw new ArgumentException("Nombre de archivo inválido.", nameof(name));
}
