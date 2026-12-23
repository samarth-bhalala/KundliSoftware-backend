namespace KundliSoftware.Services;

public sealed class LocalOrderPdfStorage(string directory) : IOrderPdfStorage
{
    public async Task SaveAsync(Guid publicId, Stream content, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(directory);
        await using var output = new FileStream(
            GetPath(publicId),
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            81920,
            useAsync: true);
        await content.CopyToAsync(output, cancellationToken);
    }

    public Task<Stream?> OpenReadAsync(Guid publicId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = GetPath(publicId);
        Stream? content = File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true)
            : null;
        return Task.FromResult(content);
    }

    public Task DeleteAsync(Guid publicId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = GetPath(publicId);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
        return Task.CompletedTask;
    }

    private string GetPath(Guid publicId) => Path.Combine(directory, $"{publicId:N}.pdf");
}
