using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text;

namespace OrderManagementSystem.Functions
{
    public class WriteToBlob
    {
        private readonly BlobContainerClient _container;
        private readonly ILogger<WriteToBlob> _logger;

        public WriteToBlob(IConfiguration config, ILogger<WriteToBlob> logger)
        {
            string conn = config["AzureStorage:ConnectionString"]
                          ?? Environment.GetEnvironmentVariable("AzureWebJobsStorage");
            _container = new BlobContainerClient(conn, "customer-logs");
            _container.CreateIfNotExists();
            _logger = logger;
        }

        // CREATE / WRITE
        [Function("WriteToBlob")]
        public async Task<HttpResponseData> Write(
            [HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
        {
            var content = await new StreamReader(req.Body).ReadToEndAsync();
            string blobName = $"log-{DateTime.UtcNow:yyyyMMdd-HHmmssfff}.txt";

            var blob = _container.GetBlobClient(blobName);
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(content));
            await blob.UploadAsync(stream, overwrite: true);

            _logger.LogInformation($"Written to Blob Storage: {blobName}");

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync($"Successfully written to Blob Storage: {blobName}");
            return response;
        }

        // GET ALL (List blobs)
        [Function("GetAllBlobs")]
        public async Task<HttpResponseData> GetAll(
            [HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequestData req)
        {
            var blobs = new List<string>();

            await foreach (BlobItem item in _container.GetBlobsAsync())
            {
                blobs.Add(item.Name);
            }

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteAsJsonAsync(blobs);
            return response;
        }

        // UPDATE (overwrite existing blob)
        [Function("UpdateBlob")]
        public async Task<HttpResponseData> Update(
            [HttpTrigger(AuthorizationLevel.Function, "put")] HttpRequestData req)
        {
            // Expecting query parameter ?name=filename.txt
            var query = System.Web.HttpUtility.ParseQueryString(req.Url.Query);
            string? blobName = query["name"];

            if (string.IsNullOrWhiteSpace(blobName))
            {
                var bad = req.CreateResponse(HttpStatusCode.BadRequest);
                await bad.WriteStringAsync("Please provide ?name=blobname.txt");
                return bad;
            }

            var content = await new StreamReader(req.Body).ReadToEndAsync();
            var blob = _container.GetBlobClient(blobName);

            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(content));
            await blob.UploadAsync(stream, overwrite: true);

            _logger.LogInformation($"Blob updated: {blobName}");

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync($"Successfully updated blob: {blobName}");
            return response;
        }
    }
}