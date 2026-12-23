namespace KundliSoftware.Services;

public interface IOrderPdfStorage
{
    Task SaveAsync(Guid publicId, Stream content, CancellationToken cancellationToken);
    Task<Stream?> OpenReadAsync(Guid publicId, CancellationToken cancellationToken);
    Task DeleteAsync(Guid publicId, CancellationToken cancellationToken);
}
