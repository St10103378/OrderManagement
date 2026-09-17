using Azure.Storage.Files.Shares;
using Azure.Storage.Files.Shares.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text;

namespace OrderManagementSystem.Functions
{
    public class WriteToAzureFiles
    {
        private readonly ShareClient _share;
        private readonly ILogger<WriteToAzureFiles> _logger;

        public WriteToAzureFiles(IConfiguration config, ILogger<WriteToAzureFiles> logger)
        {
            string conn = config["AzureStorage:ConnectionString"]
                          ?? Environment.GetEnvironmentVariable("AzureWebJobsStorage");
            _share = new ShareClient(conn, "customerfiles");
            _share.CreateIfNotExists();
            _logger = logger;
        }

        // CREATE / WRITE
        [Function("WriteToAzureFiles")]
        public async Task<HttpResponseData> Write(
            [HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
        {
            var content = await new StreamReader(req.Body).ReadToEndAsync();
            string fileName = $"file-{DateTime.UtcNow:yyyyMMdd-HHmmssfff}.txt";

            var directory = _share.GetRootDirectoryClient();
            var fileClient = directory.GetFileClient(fileName);

            byte[] bytes = Encoding.UTF8.GetBytes(content);
            await fileClient.CreateAsync(bytes.Length);
            using var stream = new MemoryStream(bytes);
            await fileClient.UploadAsync(stream);

            _logger.LogInformation($"File written to Azure Files: {fileName}");

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync($"Successfully written to Azure Files: {fileName}");
            return response;
        }

        // GET ALL (List files)
        [Function("GetAllFiles")]
        public async Task<HttpResponseData> GetAll(
            [HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequestData req)
        {
            var files = new List<string>();
            var directory = _share.GetRootDirectoryClient();

            await foreach (ShareFileItem item in directory.GetFilesAndDirectoriesAsync())
            {
                if (!item.IsDirectory)
                    files.Add(item.Name);
            }

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteAsJsonAsync(files);
            return response;
        }

        // UPDATE (overwrite existing file)
        [Function("UpdateFile")]
        public async Task<HttpResponseData> Update(
            [HttpTrigger(AuthorizationLevel.Function, "put")] HttpRequestData req)
        {
            var query = System.Web.HttpUtility.ParseQueryString(req.Url.Query);
            string? fileName = query["name"];

            if (string.IsNullOrWhiteSpace(fileName))
            {
                var bad = req.CreateResponse(HttpStatusCode.BadRequest);
                await bad.WriteStringAsync("Please provide ?name=filename.txt");
                return bad;
            }

            var content = await new StreamReader(req.Body).ReadToEndAsync();
            var directory = _share.GetRootDirectoryClient();
            var fileClient = directory.GetFileClient(fileName);

            byte[] bytes = Encoding.UTF8.GetBytes(content);
            await fileClient.CreateAsync(bytes.Length); // recreate with new size
            using var stream = new MemoryStream(bytes);
            await fileClient.UploadAsync(stream);

            _logger.LogInformation($"File updated: {fileName}");

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync($"Successfully updated file: {fileName}");
            return response;
        }
    }
}