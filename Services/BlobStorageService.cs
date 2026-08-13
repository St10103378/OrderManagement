using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
namespace OrderManagementSystem.Services
{
    public class BlobStorageService
    {

        private readonly BlobContainerClient _containerClient;

        public BlobStorageService(IConfiguration configuration)
        {
            string connectionString =
                configuration["AzureStorage:ConnectionString"];

            _containerClient = new BlobContainerClient(
                connectionString,
                "product-images"
            );

            _containerClient.CreateIfNotExists(
                PublicAccessType.None
            );
        }

        public async Task<string> UploadImageAsync(IFormFile image)
        {
            if (image == null || image.Length == 0)
            {
                return string.Empty;
            }

            string fileName =
                $"{Guid.NewGuid()}{Path.GetExtension(image.FileName)}";

            BlobClient blobClient =
                _containerClient.GetBlobClient(fileName);

            using Stream stream = image.OpenReadStream();

            await blobClient.UploadAsync(
                stream,
                new BlobHttpHeaders
                {
                    ContentType = image.ContentType
                }
            );

            return blobClient.Uri.ToString();
        }
    }
}
