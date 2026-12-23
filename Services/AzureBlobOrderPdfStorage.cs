using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace KundliSoftware.Services;

public sealed class AzureBlobOrderPdfStorage(BlobServiceClient client, IConfiguration config) : IOrderPdfStorage
{
    private readonly BlobContainerClient container = client.GetBlobContainerClient(
        config["PdfStorage:ContainerName"]
        ?? throw new InvalidOperationException("PdfStorage:ContainerName is required."));

    public async Task SaveAsync(Guid publicId, Stream content, CancellationToken cancellationToken)
    {
        var blob = container.GetBlobClient(FileName(publicId));
        await blob.UploadAsync(content, overwrite: true, cancellationToken);
        await blob.SetHttpHeadersAsync(
            new BlobHttpHeaders
            {
                ContentType = "application/pdf",
                CacheControl = "private, no-store",
            },
            cancellationToken: cancellationToken);
    }

    public async Task<Stream?> OpenReadAsync(Guid publicId, CancellationToken cancellationToken)
    {
        try
        {
            var response = await container.GetBlobClient(FileName(publicId))
                .DownloadStreamingAsync(cancellationToken: cancellationToken);
            return response.Value.Content;
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
            return null;
        }
    }

    public async Task DeleteAsync(Guid publicId, CancellationToken cancellationToken)
    {
        await container.GetBlobClient(FileName(publicId))
            .DeleteIfExistsAsync(cancellationToken: cancellationToken);
    }

    private static string FileName(Guid publicId) => $"{publicId:N}.pdf";
}
