using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;

namespace AzureContentUnderstandingDemo.Services;

public interface IBlobStorageService
{
    Task<(string sasUrl, string blobName)> UploadFileAndGetNameAsync(Stream fileStream, string fileName, string contentType);
    Task DeleteFileAsync(string blobName);
}

public class BlobStorageService : IBlobStorageService
{
    private readonly BlobContainerClient _containerClient;
    private readonly ILogger<BlobStorageService> _logger;

    public BlobStorageService(IConfiguration configuration, ILogger<BlobStorageService> logger)
    {
        var connectionString = configuration["AzureBlobStorage:ConnectionString"]
            ?? throw new InvalidOperationException("Blob storage connection string not configured");
        var containerName = configuration["AzureBlobStorage:ContainerName"]
            ?? throw new InvalidOperationException("Blob storage container name not configured");

        _containerClient = new BlobContainerClient(connectionString, containerName);
        _logger = logger;
    }

    public async Task<(string sasUrl, string blobName)> UploadFileAndGetNameAsync(Stream fileStream, string fileName, string contentType)
    {
        var extension = Path.GetExtension(fileName);
        var blobName = $"{Guid.NewGuid()}{extension}";
        var blobClient = _containerClient.GetBlobClient(blobName);

        var blobHttpHeaders = new BlobHttpHeaders { ContentType = contentType };
        await blobClient.UploadAsync(fileStream, new BlobUploadOptions { HttpHeaders = blobHttpHeaders });

        _logger.LogInformation("Uploaded blob: {BlobName}", blobName);

        // Generate SAS URL valid for 15 minutes
        var sasUri = blobClient.GenerateSasUri(BlobSasPermissions.Read, DateTimeOffset.UtcNow.AddMinutes(15));
        return (sasUri.ToString(), blobName);
    }

    public async Task DeleteFileAsync(string blobName)
    {
        var blobClient = _containerClient.GetBlobClient(blobName);
        await blobClient.DeleteIfExistsAsync();
        _logger.LogInformation("Deleted blob: {BlobName}", blobName);
    }
}
