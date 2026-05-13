using Azure.Storage.Blobs;
using Azure.Storage.Sas;

namespace SmartAttendance.Application.Services.AzureBlob
{
    public class AzureBlobStorageService : IFileStorageService
    {
        private readonly BlobServiceClient _blobServiceClient;
        private readonly string _containerName = "dataset";

        public AzureBlobStorageService(BlobServiceClient blobServiceClient)
        {
            _blobServiceClient = blobServiceClient;
        }

        public async Task<string> UploadFileAsync(string fileName, Stream fileStream, string? filePath)
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
            await containerClient.CreateIfNotExistsAsync();
            filePath = string.IsNullOrEmpty(filePath) ? "" : filePath.TrimEnd('/') + '/';
            var blobName = $"{filePath}{fileName}";
            var blobClient = containerClient.GetBlobClient(blobName);
            await blobClient.UploadAsync(fileStream, overwrite: true);
            var sasUri = GenerateSasToken(blobClient, BlobSasPermissions.Read | BlobSasPermissions.Write,
                DateTimeOffset.Now.AddYears(10));
            return sasUri.ToString();
        }

        public async Task<Stream> DownloadFileAsync(string fileName)
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
            var blobClient = containerClient.GetBlobClient(fileName);
            var sasUri = GenerateSasToken(blobClient, BlobSasPermissions.Read, DateTimeOffset.UtcNow.AddHours(1));
            var sasBlobClient = new BlobClient(sasUri);
            var response = await sasBlobClient.DownloadAsync();
            return response.Value.Content;
        }

        public async Task DeleteFileAsync(string fileName)
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
            var blobClient = containerClient.GetBlobClient(fileName);
            await blobClient.DeleteIfExistsAsync();
        }

        public async Task<bool> FileExistsAsync(string fileName)
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
            var blobClient = containerClient.GetBlobClient(fileName);
            return await blobClient.ExistsAsync();
        }


        private static Uri GenerateSasToken(BlobClient blobClient, BlobSasPermissions permissions,
            DateTimeOffset expiration)
        {
            if (!blobClient.CanGenerateSasUri)
            {
                throw new InvalidOperationException("The BlobClient cannot generate a SAS URI. Make sure your storage account allows SAS token generation.");
            }

            var sasBuilder = new BlobSasBuilder
            {
                BlobContainerName = blobClient.BlobContainerName,
                BlobName = blobClient.Name,
                Resource = "b", // "b" means it's for a blob resource
                StartsOn = DateTimeOffset.UtcNow,
                ExpiresOn = expiration // Set the expiration time for the SAS token
            };
            sasBuilder.SetPermissions(permissions);
            return blobClient.GenerateSasUri(sasBuilder);
        }
    }
}