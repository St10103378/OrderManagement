using System.Text;
using Azure.Storage.Files.Shares;
using Azure.Storage.Files.Shares.Models;

namespace OrderManagementSystem.Services
{
    public class FileStorageService
    {
        private readonly ShareClient _shareClient;

        public FileStorageService(IConfiguration configuration)
        {
            string connectionString =
                configuration["AzureStorage:ConnectionString"];

            _shareClient = new ShareClient(
                connectionString,
                "logs"
            );

            _shareClient.CreateIfNotExists();
        }

        public async Task WriteLogAsync(string message)
        {
            ShareDirectoryClient directory =
                _shareClient.GetRootDirectoryClient();

            string fileName =
                $"Customer-{DateTime.UtcNow:yyyy-MM-dd}.log";

            ShareFileClient file =
                directory.GetFileClient(fileName);

            string logMessage =
                $"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} - {message}{Environment.NewLine}";

            byte[] bytes = Encoding.UTF8.GetBytes(logMessage);

            if (!await file.ExistsAsync())
            {
                await file.CreateAsync(bytes.Length);

                using MemoryStream stream =
                    new MemoryStream(bytes);

                await file.UploadRangeAsync(
                    new Azure.HttpRange(0, bytes.Length),
                    stream);
            }
            else
            {
                // Existing file - create a separate log entry file
                string entryFileName =
                    $"Customer-{DateTime.UtcNow:yyyy-MM-dd-HHmmssfff}.log";

                ShareFileClient entryFile =
                    directory.GetFileClient(entryFileName);

                await entryFile.CreateAsync(bytes.Length);

                using MemoryStream stream =
                    new MemoryStream(bytes);

                await entryFile.UploadRangeAsync(
                    new Azure.HttpRange(0, bytes.Length),
                    stream);
            }
        }
        public async Task WriteProductLogAsync(string message)
        {
            ShareDirectoryClient directory =
                _shareClient.GetRootDirectoryClient();

            string fileName =
                $"Product-{DateTime.UtcNow:yyyy-MM-dd}.log";

            ShareFileClient file =
                directory.GetFileClient(fileName);

            string logMessage =
                $"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} - {message}{Environment.NewLine}";

            byte[] bytes = Encoding.UTF8.GetBytes(logMessage);

            if (!await file.ExistsAsync())
            {
                await file.CreateAsync(bytes.Length);

                using MemoryStream stream =
                    new MemoryStream(bytes);

                await file.UploadRangeAsync(
                    new Azure.HttpRange(0, bytes.Length),
                    stream);
            }
            else
            {
                // Existing file - create a separate log entry file
                string entryFileName =
                    $"Product-{DateTime.UtcNow:yyyy-MM-dd-HHmmssfff}.log";

                ShareFileClient entryFile =
                    directory.GetFileClient(entryFileName);

                await entryFile.CreateAsync(bytes.Length);

                using MemoryStream stream =
                    new MemoryStream(bytes);

                await entryFile.UploadRangeAsync(
                    new Azure.HttpRange(0, bytes.Length),
                    stream);
            }
        }

        public async Task WriteOrderLogAsync(string message)
        {
            ShareDirectoryClient directory =
                _shareClient.GetRootDirectoryClient();

            string fileName =
                $"Order-{DateTime.UtcNow:yyyy-MM-dd}.log";

            ShareFileClient file =
                directory.GetFileClient(fileName);

            string logMessage =
                $"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} - {message}{Environment.NewLine}";

            byte[] bytes = Encoding.UTF8.GetBytes(logMessage);

            if (!await file.ExistsAsync())
            {
                await file.CreateAsync(bytes.Length);

                using MemoryStream stream =
                    new MemoryStream(bytes);

                await file.UploadRangeAsync(
                    new Azure.HttpRange(0, bytes.Length),
                    stream);
            }
            else
            {
                // Existing file - create a separate log entry file
                string entryFileName =
                    $"Order-{DateTime.UtcNow:yyyy-MM-dd-HHmmssfff}.log";

                ShareFileClient entryFile =
                    directory.GetFileClient(entryFileName);

                await entryFile.CreateAsync(bytes.Length);

                using MemoryStream stream =
                    new MemoryStream(bytes);

                await entryFile.UploadRangeAsync(
                    new Azure.HttpRange(0, bytes.Length),
                    stream);
            }
        }
        public async Task<List<string>> GetLogFilesAsync()
        {
            List<string> files = new List<string>();

            ShareDirectoryClient directory =
                _shareClient.GetRootDirectoryClient();

            await foreach (var item in directory.GetFilesAndDirectoriesAsync())
            {
                if (!item.IsDirectory)
                {
                    files.Add(item.Name);
                }
            }

            return files;
        }

        public async Task<string> GetLogContentAsync(string fileName)
        {
            ShareDirectoryClient directory =
                _shareClient.GetRootDirectoryClient();

            ShareFileClient file =
                directory.GetFileClient(fileName);

            if (!await file.ExistsAsync())
            {
                return "Log file not found.";
            }

            ShareFileDownloadInfo download =
                await file.DownloadAsync();

            using StreamReader reader =
                new StreamReader(download.Content);

            return await reader.ReadToEndAsync();
        }
        public async Task<byte[]> DownloadLogAsync(
         string fileName)
        {
            ShareDirectoryClient directory =
                _shareClient.GetRootDirectoryClient();

            ShareFileClient file =
                directory.GetFileClient(fileName);

            var response =
                await file.DownloadAsync();

            using MemoryStream memoryStream =
                new MemoryStream();

            await response.Value.Content.CopyToAsync(
                memoryStream);

            return memoryStream.ToArray();
        }
    }
}
    
