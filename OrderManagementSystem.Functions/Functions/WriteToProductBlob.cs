using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace OrderManagementSystem.Functions.Functions
{
    internal class WriteToProductBlob
    {
        private readonly BlobContainerClient _container;
        private readonly ILogger<WriteToProductBlob> _logger;

        public WriteToProductBlob(IConfiguration config, ILogger<WriteToProductBlob> logger)
        {
            string conn = config["AzureStorage:ConnectionString"]
                          ?? Environment.GetEnvironmentVariable("AzureWebJobsStorage");
            _container = new BlobContainerClient(conn, "product-images");
            _container.CreateIfNotExists();
            _logger = logger;
        }

        // CREATE / WRITE
        [Function("WriteToProductBlob")]
        public async Task<HttpResponseData> Write(
            [HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
        {
            var content = await new StreamReader(req.Body).ReadToEndAsync();
            string blobName = $"image-{DateTime.UtcNow:yyyyMMdd-HHmmssfff}.txt";

            var blob = _container.GetBlobClient(blobName);
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(content));
            await blob.UploadAsync(stream, overwrite: true);

            _logger.LogInformation($"Written to Blob Storage: {blobName}");

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync($"Successfully written to Blob Storage: {blobName}");
            return response;
        }

        // GET ALL (List blobs)
        [Function("GetAllProductBlobs")]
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
        [Function("UpdateProductBlob")]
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
